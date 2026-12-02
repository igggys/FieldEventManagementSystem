namespace FieldEventManagementSystem.DomainModel
{
    public class EventMessage
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public GeographicCoordinates Coordinates { get; set; } = null!;
        public string Address { get; set; } = null!;
        public EventPriority EventPriority { get; set; } = EventPriority.Normal;
        public EventStatus EventStatus { get; set; } = EventStatus.Received;
        public Guid? AssignedEmployeeId { get; set; }
        public EventSource EventSource { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
    }
}
