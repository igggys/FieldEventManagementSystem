namespace FieldEventManagementSystem.WebAgent.ServiceModel
{
    public class BackendNewEventRequest
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public Coordinates Coordinates { get; set; } = null!;
        public string Address { get; set; } = null!;
        public EventSource EventSource { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }

    public class EventSource
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = null!;
        public int SourceType { get; set; }
    }
}
