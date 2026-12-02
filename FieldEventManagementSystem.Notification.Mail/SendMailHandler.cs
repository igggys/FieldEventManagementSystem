namespace FieldEventManagementSystem.Notification.Mail
{
    using Microsoft.Extensions.Logging;
    using NServiceBus;

    public class SendMailHandler(IMailSender mailSender, ILogger<SendMailHandler> logger) : IHandleMessages<SendMailCommand>
    {
        public async Task Handle(SendMailCommand message, IMessageHandlerContext context)
        {
            await mailSender.SendAsync(message, context.CancellationToken);
            logger.LogInformation("Mail sent to {To}. Subject: {Subject}", message.To, message.Subject);
        }
    }
}
