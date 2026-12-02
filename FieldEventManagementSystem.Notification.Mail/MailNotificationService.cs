namespace FieldEventManagementSystem.Notification.Mail
{
    using FieldEventManagementSystem.Options;
    using Microsoft.Extensions.Logging;
    using NServiceBus;

    public class MailNotificationService(IMessageSession messageSession, Mail mail, ILogger<MailNotificationService> logger) : IMailNotificationService
    {
        public Task SendAsync(
            string to,
            string subject,
            string body,
            bool isHtml = false,
            CancellationToken cancellationToken = default)
        {
            return SendAsync(new SendMailCommand
            {
                To = to,
                Subject = subject,
                Body = body,
                IsHtml = isHtml
            }, cancellationToken);
        }

        public Task SendAsync(SendMailCommand message, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(message);
            if (!mail.IsEnabled)
            {
                logger.LogWarning(
                    "Mail notifications are disabled ({Reason}). Message to {To} was not queued.",
                    mail.DisabledReason,
                    message.To);
                return Task.CompletedTask;
            }

            return messageSession.SendLocal(message, cancellationToken);
        }
    }
}
