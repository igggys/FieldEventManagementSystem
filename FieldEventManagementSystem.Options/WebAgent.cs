namespace FieldEventManagementSystem.Options
{
    public class WebAgent
    {
        public const string SectionName = "WebAgent";
        public const string AuthenticationScheme = "ApiKey";
        public string ApiKey { get; set; } = null!;
    }
}
