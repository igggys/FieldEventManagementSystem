namespace FieldEventManagementSystem.Options
{
    public class Backend
    {
        public const string SectionName = "Backend";
        public const string HttpClientName = "Backend";
        public const string ApiKeyHeaderName = "X-Api-Key";
        public string BaseAddress { get; set; } = null!;
        public string ApiKey { get; set; } = null!;
    }
}
