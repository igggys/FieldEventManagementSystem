namespace FieldEventManagementSystem.WebAgent.ApplicationModel
{
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.Notification.Mail;
    using FieldEventManagementSystem.Options;
    using FieldEventManagementSystem.WebAgent.ServiceModel;
    using FieldEventManagementSystem.WebAgent.ServiceModel.Implementation;
    using HealthChecks.UI.Client;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Diagnostics.HealthChecks;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Diagnostics.HealthChecks;
    using Microsoft.Extensions.Logging;
    using NServiceBus;
    using NServiceBus.Persistence.Sql;
    using Serilog;

    public static class ApplicationExtensions
    {
        public static WebApplicationBuilder AddSerilog(this WebApplicationBuilder builder)
        {
            builder.Host.UseSerilog((context, configuration) =>
                configuration.ReadFrom.Configuration(context.Configuration));
            return builder;
        }

        public static IServiceCollection AddApplicationModel(this IServiceCollection services, IConfiguration configuration)
        {
            var nominatim = configuration.GetSection(Nominatim.SectionName).Get<Nominatim>();
            if (string.IsNullOrWhiteSpace(nominatim?.BaseAddress) || string.IsNullOrWhiteSpace(nominatim.UserAgent))
                throw new InvalidOperationException("Nominatim:BaseAddress and Nominatim:UserAgent are not configured.");

            var backend = configuration.GetSection(Backend.SectionName).Get<Backend>();
            if (string.IsNullOrWhiteSpace(backend?.BaseAddress) || string.IsNullOrWhiteSpace(backend.ApiKey))
                throw new InvalidOperationException("Backend:BaseAddress and Backend:ApiKey are not configured.");

            var sqlConnection = configuration["SqlConnection:ConnectionString"];
            RequiredSqlConnection.EnsureExists(sqlConnection, "SqlConnection:ConnectionString");

            var hosting = ReadHosting(configuration);
            services.Configure<Hosting>(options => options.Mode = hosting.Mode);
            services.AddSingleton(hosting);
            services.AddSingleton(configuration.GetSection(Frontend.SectionName).Get<Frontend>() ?? new Frontend());

            services.AddControllers();
            if (hosting.IsTest)
                services.AddEndpointsApiExplorer();
            services.AddHealthChecks()
                .AddCheck("self", () => HealthCheckResult.Healthy("WebAgent is running"))
                .AddCheck<DatabaseHealthCheck>("database")
                .AddCheck<DiskStorageHealthCheck>("disk")
                .AddCheck<MemoryHealthCheck>("memory")
                .AddCheck<NetworkHealthCheck>("network");
            services.AddTransient<InProcessHealthCheckHandler>();
            services.AddHealthChecksUI(options =>
                {
                    options.SetEvaluationTimeInSeconds(5);
                    options.AddHealthCheckEndpoint("WebAgent", "http://localhost/health");
                    options.UseApiEndpointDelegatingHandler<InProcessHealthCheckHandler>();
                })
                .AddInMemoryStorage();
            if (hosting.IsTest)
                services.AddSwagger();
            services.AddHttpClient(Nominatim.HttpClientName, client =>
            {
                client.BaseAddress = new Uri(nominatim.BaseAddress);
                client.DefaultRequestHeaders.UserAgent.ParseAdd(nominatim.UserAgent);
            });
            services.AddHttpClient(Backend.HttpClientName, client =>
            {
                client.BaseAddress = new Uri(backend.BaseAddress);
                client.DefaultRequestHeaders.Add(Backend.ApiKeyHeaderName, backend.ApiKey);
            });
            services.AddTransient<IAddressGeocoder, AddressGeocoder>();
            services.AddTransient<QueryService>();
            services.AddRepository(sqlConnection!);
            services.AddMailNotification(configuration);
            return services;
        }

        public static WebApplicationBuilder AddNServiceBus(this WebApplicationBuilder builder)
        {
            var configuration = builder.Configuration;
            var serviceBus = configuration.GetSection(ServiceBus.SectionName).Get<ServiceBus>() ?? new ServiceBus();
            if (string.IsNullOrWhiteSpace(serviceBus.EndpointName))
                throw new InvalidOperationException("ServiceBus:EndpointName is not configured.");
            RequiredSqlConnection.EnsureExists(serviceBus.ConnectionString, "ServiceBus:ConnectionString");

            var licensePath = Path.Combine(builder.Environment.ContentRootPath, "License.xml");
            if (!File.Exists(licensePath))
                licensePath = Path.Combine(AppContext.BaseDirectory, "License.xml");
            if (!File.Exists(licensePath))
                throw new InvalidOperationException("NServiceBus license file License.xml was not found.");

            var endpointConfiguration = new EndpointConfiguration(serviceBus.EndpointName);
            endpointConfiguration.LicensePath(licensePath);
            endpointConfiguration.EnableInstallers();
            endpointConfiguration.UseSerialization<SystemJsonSerializer>();
            endpointConfiguration.UseTransport(new SqlServerTransport(serviceBus.ConnectionString)
            {
                TransportTransactionMode = TransportTransactionMode.ReceiveOnly
            });

            var persistence = endpointConfiguration.UsePersistence<SqlPersistence>();
            persistence.SqlDialect<SqlDialect.MsSqlServer>();
            persistence.ConnectionBuilder(() => new Microsoft.Data.SqlClient.SqlConnection(serviceBus.ConnectionString));

            var recoverability = endpointConfiguration.Recoverability();
            recoverability.Immediate(immediate => immediate.NumberOfRetries(serviceBus.ImmediateRetries));
            recoverability.Delayed(delayed =>
            {
                delayed.NumberOfRetries(serviceBus.DelayedRetries);
                delayed.TimeIncrease(TimeSpan.FromSeconds(serviceBus.DelayedRetrySeconds));
            });
            var mail = configuration.GetSection(Mail.SectionName).Get<Mail>() ?? new Mail();
            var mailRetries = mail.RetryCount > 0 ? mail.RetryCount : 10;
            var mailRetrySeconds = mail.RetrySeconds > 0 ? mail.RetrySeconds : 10;
            var backendRetries = serviceBus.DelayedRetries > 0 ? serviceBus.DelayedRetries : 3;
            var backendRetrySeconds = serviceBus.DelayedRetrySeconds > 0 ? serviceBus.DelayedRetrySeconds : 10;
            recoverability.CustomPolicy((config, context) =>
            {
                if (MailRecoverability.IsMailMessage(context))
                    return MailRecoverability.CreateAction(config, context, mailRetries, mailRetrySeconds);

                if (MailRecoverability.IsEnclosedType(context, typeof(SubmitNewEventCommand))
                    || MailRecoverability.IsEnclosedType(context, typeof(PersistNewEventCommand)))
                    return MailRecoverability.CreateAction(config, context, backendRetries, backendRetrySeconds);

                return DefaultRecoverabilityPolicy.Invoke(config, context);
            });

            endpointConfiguration.Conventions()
                .DefiningCommandsAs(type =>
                    type.IsClass && (typeof(IAgentCommand).IsAssignableFrom(type) || MailServiceCollectionExtensions.IsMailCommand(type)));

            builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

            return builder;
        }

        private static void EnsureBusinessSchema(WebApplication app)
        {
            try
            {
                using var scope = app.Services.CreateScope();
                var repository = scope.ServiceProvider.GetRequiredService<Repository>();
                repository.EnsureDatabaseAsync().GetAwaiter().GetResult();
            }
            catch (Exception exception)
            {
                Log.Error(exception, "Cannot initialize business database schema. WebAgent will not start.");
                throw new InvalidOperationException("Cannot initialize business database schema. WebAgent will not start.", exception);
            }
        }

        private static Hosting ReadHosting(IConfiguration configuration)
        {
            return Hosting.Create(configuration[$"{Hosting.SectionName}:Mode"]);
        }

        public static WebApplication AddUsings(this WebApplication app)
        {
            var hosting = app.Services.GetRequiredService<Hosting>();
            app.Logger.LogInformation("WebAgent hosting mode: {Mode}", hosting.Mode);
            var mail = app.Services.GetRequiredService<Mail>();
            if (mail.IsEnabled)
                app.Logger.LogInformation("Mail notifications enabled. SMTP {Host}:{Port} as {UserName}.", mail.Host, mail.Port, mail.UserName);
            else
                app.Logger.LogWarning(
                    "Mail notifications are disabled. {Reason} WebAgent will continue without sending dispatcher email.",
                    mail.DisabledReason);
            var frontend = app.Services.GetRequiredService<Frontend>();
            if (string.IsNullOrWhiteSpace(frontend.PublicUrl))
                app.Logger.LogWarning("Frontend:PublicUrl is not configured. Dispatcher mail will not include a deep link.");
            else
                app.Logger.LogInformation("Frontend public URL for mail deep links: {PublicUrl}", frontend.PublicUrl);
            EnsureBusinessSchema(app);
            app.UseSerilogRequestLogging();
            if (hosting.IsTest)
                app.UseSwaggerApp();
            app.UseHttpsRedirection();
            app.UseAuthorization();
            app.MapControllers();
            app.MapHealthChecks("/health", new HealthCheckOptions
            {
                Predicate = _ => true,
                ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
            }).AllowAnonymous();
            app.MapHealthChecksUI(options =>
            {
                options.UIPath = "/health-ui";
                options.ApiPath = "/health-ui-api";
                options.ResourcesPath = "/health-ui-resources";
                options.UseRelativeApiPath = false;
                options.UseRelativeResourcesPath = false;
                options.UseRelativeWebhookPath = false;
            }).AllowAnonymous();
            return app;
        }

        internal static IServiceCollection AddSwagger(this IServiceCollection services)
        {
            services.AddOpenApi();
            services.AddSwaggerGen();
            return services;
        }

        internal static WebApplication UseSwaggerApp(this WebApplication app)
        {
            app.MapOpenApi();
            app.UseSwagger();
            app.UseSwaggerUI();
            return app;
        }
    }
}
