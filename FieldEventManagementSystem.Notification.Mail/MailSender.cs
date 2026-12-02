namespace FieldEventManagementSystem.Notification.Mail
{
    using FieldEventManagementSystem.Options;
    using MailKit;
    using MailKit.Net.Smtp;
    using MailKit.Security;
    using MimeKit;

    public class MailSender(Mail options) : IMailSender
    {
        private readonly Mail options = options;

        public async Task SendAsync(SendMailCommand message, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(message);

            if (string.IsNullOrWhiteSpace(message.To))
                throw new ArgumentException("Recipient is required.", nameof(message));

            var fromAddress = options.UserName.Trim();
            var from = new MailboxAddress(options.FromName, fromAddress);

            var mime = new MimeMessage();
            mime.From.Add(from);
            mime.Sender = from;
            foreach (var address in SplitAddresses(message.To))
                mime.To.Add(MailboxAddress.Parse(address));
            foreach (var address in SplitAddresses(message.Cc))
                mime.Cc.Add(MailboxAddress.Parse(address));
            mime.Subject = message.Subject ?? string.Empty;
            mime.Body = new TextPart(message.IsHtml ? "html" : "plain")
            {
                Text = message.Body ?? string.Empty
            };

            using var client = new SmtpClient();
            await client.ConnectAsync(
                options.Host,
                options.Port,
                options.Port == 465
                    ? SecureSocketOptions.SslOnConnect
                    : options.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
                cancellationToken);
            await client.AuthenticateAsync(fromAddress, options.NormalizedPassword, cancellationToken);
            await client.SendAsync(mime, cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }

        private static IEnumerable<string> SplitAddresses(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                yield break;

            foreach (var part in value.Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                yield return part;
        }
    }
}
