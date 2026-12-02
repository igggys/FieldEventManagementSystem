namespace FieldEventManagementSystem.Notification.Mail
{
    public class SendMailCommand : IMailCommand
    {
        public string To { get; set; } = null!;

        public string? Cc { get; set; }

        public string Subject { get; set; } = null!;

        public string Body { get; set; } = null!;

        public bool IsHtml { get; set; }
    }
}
