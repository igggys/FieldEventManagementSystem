namespace FieldEventManagementSystem.Options
{
    public class Mail
    {
        public const string SectionName = "Mail";

        public string Host { get; set; } = "smtp.gmail.com";

        public int Port { get; set; } = 587;

        public bool EnableSsl { get; set; } = true;

        public string UserName { get; set; } = null!;

        public string Password { get; set; } = null!;

        public string FromName { get; set; } = "Field Event Management";

        public int RetryCount { get; set; } = 10;

        public int RetrySeconds { get; set; } = 10;

        public string NormalizedPassword =>
            new string((Password ?? string.Empty).Where(character => !char.IsWhiteSpace(character)).ToArray());

        public string? DisabledReason
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Host)
                    || string.IsNullOrWhiteSpace(UserName)
                    || string.IsNullOrWhiteSpace(Password))
                    return "Mail:Host, Mail:UserName and Mail:Password are not configured.";

                if (Port is < 1 or > 65535)
                    return "Mail:Port must be between 1 and 65535.";

                return null;
            }
        }

        public bool IsEnabled => DisabledReason is null;
    }
}
