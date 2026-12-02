namespace FieldEventManagementSystem.Notification.Mail
{
    public interface IMailSender
    {
        Task SendAsync(SendMailCommand message, CancellationToken cancellationToken = default);
    }
}
