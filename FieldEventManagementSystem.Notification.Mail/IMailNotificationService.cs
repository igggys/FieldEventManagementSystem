namespace FieldEventManagementSystem.Notification.Mail
{
    public interface IMailNotificationService
    {
        Task SendAsync(
            string to,
            string subject,
            string body,
            bool isHtml = false,
            CancellationToken cancellationToken = default);

        Task SendAsync(SendMailCommand message, CancellationToken cancellationToken = default);
    }
}
