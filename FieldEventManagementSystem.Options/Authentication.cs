namespace FieldEventManagementSystem.Options
{
    public class Authentication
    {
        public const string SectionName = "Authentication";

        public string Issuer { get; set; } = "FieldEventManagementSystem";

        public string Audience { get; set; } = "FieldEventManagementSystem";

        public string SigningKey { get; set; } = null!;

        public int TokenLifetimeMinutes { get; set; } = 480;
    }
}
