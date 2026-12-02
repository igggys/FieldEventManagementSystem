namespace FieldEventManagementSystem.Notification.Mail
{
    using FieldEventManagementSystem.Options;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using NServiceBus;

    public static class MailServiceCollectionExtensions
    {
        public static IServiceCollection AddMailNotification(this IServiceCollection services, IConfiguration configuration)
        {
            var mail = configuration.GetSection(Mail.SectionName).Get<Mail>() ?? new Mail();
            if (mail.RetryCount <= 0)
                mail.RetryCount = 10;

            services.AddSingleton(mail);
            if (mail.IsEnabled)
                services.AddSingleton<IMailSender, MailSender>();
            else
                services.AddSingleton<IMailSender, DisabledMailSender>();
            services.AddSingleton<IMailNotificationService, MailNotificationService>();
            return services;
        }

        public static bool IsMailCommand(Type type)
        {
            return type.IsClass && typeof(IMailCommand).IsAssignableFrom(type);
        }

        public static RecoverabilitySettings UseMailRecoverability(this RecoverabilitySettings recoverability, int retryCount = 10, int retrySeconds = 10)
        {
            recoverability.CustomPolicy((config, context) =>
            {
                if (MailRecoverability.IsMailMessage(context))
                    return MailRecoverability.CreateAction(config, context, retryCount, retrySeconds);

                return DefaultRecoverabilityPolicy.Invoke(config, context);
            });
            return recoverability;
        }
    }
}
