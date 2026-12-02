namespace FieldEventManagementSystem.Options
{
    public class ServiceBus
    {
        public const string SectionName = "ServiceBus";
        public string EndpointName { get; set; } = "WebAgent";
        public string ConnectionString { get; set; } = null!;
        public int ImmediateRetries { get; set; } = 3;
        public int DelayedRetries { get; set; } = 3;
        public int DelayedRetrySeconds { get; set; } = 10;
    }
}
