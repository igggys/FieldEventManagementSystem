namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Text;
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.Notification.Mail;
    using FieldEventManagementSystem.Options;
    using HealthChecks.UI.Client;
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Authentication.JwtBearer;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Diagnostics.HealthChecks;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Diagnostics.HealthChecks;
    using Microsoft.Extensions.Logging;
    using Microsoft.IdentityModel.Tokens;
    using Microsoft.OpenApi;
    using NServiceBus;
    using NServiceBus.Persistence.Sql;
    using Serilog;
    using AuthenticationOptions = FieldEventManagementSystem.Options.Authentication;
    using CorsOptions = FieldEventManagementSystem.Options.Cors;
    using WebAgentOptions = FieldEventManagementSystem.Options.WebAgent;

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
            var connectionString = configuration["SqlConnection:ConnectionString"];
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Connection string SqlConnection:ConnectionString is not configured.");

            var authentication = configuration.GetSection(AuthenticationOptions.SectionName).Get<AuthenticationOptions>();
            if (string.IsNullOrWhiteSpace(authentication?.Issuer)
                || string.IsNullOrWhiteSpace(authentication.Audience)
                || string.IsNullOrWhiteSpace(authentication.SigningKey)
                || authentication.SigningKey.Length < 32
                || authentication.TokenLifetimeMinutes <= 0)
                throw new InvalidOperationException("Authentication settings are not configured.");

            var webAgent = configuration.GetSection(WebAgentOptions.SectionName).Get<WebAgentOptions>();
            if (string.IsNullOrWhiteSpace(webAgent?.ApiKey))
                throw new InvalidOperationException("WebAgent:ApiKey is not configured.");

            var hosting = ReadHosting(configuration);
            services.Configure<Hosting>(options => options.Mode = hosting.Mode);
            services.AddSingleton(hosting);
            services.AddSingleton(configuration.GetSection(Frontend.SectionName).Get<Frontend>() ?? new Frontend());

            services.Configure<AuthenticationOptions>(configuration.GetSection(AuthenticationOptions.SectionName));
            services.Configure<WebAgentOptions>(configuration.GetSection(WebAgentOptions.SectionName));
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(WebAgentOptions.AuthenticationScheme, _ => { })
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = authentication.Issuer,
                        ValidAudience = authentication.Audience,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(authentication.SigningKey)),
                        ClockSkew = TimeSpan.FromMinutes(1)
                    };
                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(accessToken)
                                && context.HttpContext.Request.Path.StartsWithSegments("/hubs/presence"))
                                context.Token = accessToken;

                            return Task.CompletedTask;
                        },
                        OnTokenValidated = async context =>
                        {
                            var guard = context.HttpContext.RequestServices.GetRequiredService<EmployeeTokenGuard>();
                            var principal = context.Principal;
                            if (principal is null)
                            {
                                context.Fail("Employee id is missing.");
                                return;
                            }

                            var reason = await guard.RejectReasonAsync(principal, context.HttpContext.RequestAborted);
                            if (reason is not null)
                                context.Fail(reason);
                        }
                    };
                });
            services.AddAuthorization();
            var cors = configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>();
            if (cors?.Origins is null || cors.Origins.Length == 0 || cors.Origins.Any(string.IsNullOrWhiteSpace))
                throw new InvalidOperationException("Cors:Origins is not configured.");

            services.AddCors(options =>
            {
                options.AddPolicy(CorsOptions.SectionName, policy =>
                    policy.WithOrigins(cors.Origins).AllowAnyHeader().AllowAnyMethod());
            });
            services.AddSignalR();
            services.AddControllers();
            if (hosting.IsTest)
                services.AddEndpointsApiExplorer();
            services.AddHealthChecks()
                .AddCheck("self", () => HealthCheckResult.Healthy("BackendApplication is running"))
                .AddCheck<DatabaseHealthCheck>("database")
                .AddCheck<DiskStorageHealthCheck>("disk")
                .AddCheck<MemoryHealthCheck>("memory")
                .AddCheck<NetworkHealthCheck>("network");
            services.AddTransient<InProcessHealthCheckHandler>();
            services.AddHealthChecksUI(options =>
                {
                    options.SetEvaluationTimeInSeconds(5);
                    options.AddHealthCheckEndpoint("BackendApplication", "http://localhost/health");
                    options.UseApiEndpointDelegatingHandler<InProcessHealthCheckHandler>();
                })
                .AddInMemoryStorage();
            if (hosting.IsTest)
                services.AddSwagger();
            services.AddTransient<Hasher>();
            services.AddScoped<AuthenticationService>();
            services.AddScoped<EmployeeTokenGuard>();
            services.AddScoped<PanelService>();
            services.AddScoped<EventDeskService>();
            services.AddScoped<EmployeesService>();
            services.AddSingleton<IDeskPublisher, DeskPublisher>();
            services.AddSingleton<PresenceTracker>();
            services.AddSingleton<PresenceService>();
            services.AddSingleton<IDeskMembership>(provider => provider.GetRequiredService<PresenceService>());
            services.AddRepository(connectionString);
            services.AddMailNotification(configuration);
            return services;
        }

        public static WebApplicationBuilder AddNServiceBus(this WebApplicationBuilder builder)
        {
            var configuration = builder.Configuration;
            var serviceBus = configuration.GetSection(ServiceBus.SectionName).Get<ServiceBus>() ?? new ServiceBus();
            if (string.IsNullOrWhiteSpace(serviceBus.EndpointName))
                throw new InvalidOperationException("ServiceBus:EndpointName is not configured.");
            if (string.IsNullOrWhiteSpace(serviceBus.ConnectionString))
                throw new InvalidOperationException("Connection string ServiceBus:ConnectionString is not configured.");

            EnsureTransportDatabaseExists(serviceBus.ConnectionString);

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
            recoverability.UseMailRecoverability(mail.RetryCount > 0 ? mail.RetryCount : 10, mail.RetrySeconds > 0 ? mail.RetrySeconds : 10);

            endpointConfiguration.Conventions()
                .DefiningCommandsAs(MailServiceCollectionExtensions.IsMailCommand);

            builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

            return builder;
        }

        private static void EnsureTransportDatabaseExists(string connectionString)
        {
            var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
            var databaseName = builder.InitialCatalog;
            if (string.IsNullOrWhiteSpace(databaseName))
                throw new InvalidOperationException("ServiceBus:ConnectionString does not contain a database name.");

            builder.InitialCatalog = "master";
            using var connection = new Microsoft.Data.SqlClient.SqlConnection(builder.ConnectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = """
                IF DB_ID(@name) IS NULL
                BEGIN
                    DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
                    EXEC(@sql);
                END
                """;
            command.Parameters.Add(new Microsoft.Data.SqlClient.SqlParameter("@name", databaseName));
            command.ExecuteNonQuery();
        }

        private static Hosting ReadHosting(IConfiguration configuration)
        {
            return Hosting.Create(configuration[$"{Hosting.SectionName}:Mode"]);
        }

        public static WebApplication AddUsings(this WebApplication app)
        {
            var hosting = app.Services.GetRequiredService<Hosting>();
            app.Logger.LogInformation("Backend hosting mode: {Mode}", hosting.Mode);
            var mail = app.Services.GetRequiredService<Mail>();
            if (mail.IsEnabled)
                app.Logger.LogInformation("Mail notifications enabled. SMTP {Host}:{Port} as {UserName}.", mail.Host, mail.Port, mail.UserName);
            else
                app.Logger.LogWarning(
                    "Mail notifications are disabled. {Reason} Backend will continue without sending email.",
                    mail.DisabledReason);
            var frontend = app.Services.GetRequiredService<Frontend>();
            if (string.IsNullOrWhiteSpace(frontend.PublicUrl))
                app.Logger.LogWarning("Frontend:PublicUrl is not configured. Assignment mail will not include a deep link.");
            else
                app.Logger.LogInformation("Frontend public URL for mail deep links: {PublicUrl}", frontend.PublicUrl);
            app.UseSerilogRequestLogging();
            if (hosting.IsTest)
                app.UseSwaggerApp();
            app.UseHttpsRedirection();
            app.UseCors(CorsOptions.SectionName);
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.MapHub<PresenceHub>("/hubs/presence");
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
            services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = Backend.ApiKeyHeaderName,
                    Description = "Ключ WebAgent. Значение из WebAgent:ApiKey, заголовок X-Api-Key."
                });
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT сотрудника из POST /api/Authentication/Login."
                });
                options.OperationFilter<SwaggerAuthorizationFilter>();
            });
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
