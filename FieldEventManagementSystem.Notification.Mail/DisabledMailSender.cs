namespace FieldEventManagementSystem.Notification.Mail
{
    using FieldEventManagementSystem.Options;
    using Microsoft.Extensions.Logging;

    public class DisabledMailSender(Mail options, ILogger<DisabledMailSender> logger) : IMailSender
    {
        public Task SendAsync(SendMailCommand message, CancellationToken cancellationToken = default)
        {
            logger.LogWarning(
                "Mail notifications are disabled ({Reason}). Message to {To} was not sent.",
                options.DisabledReason,
                message?.To);
            return Task.CompletedTask;
        }
    }
}
