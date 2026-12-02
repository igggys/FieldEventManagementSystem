namespace FieldEventManagementSystem.WebAgent.ServiceModel
{
    public class NewEventRequest
    {
        public Guid SourceId { get; set; }
        public string? SignalDescription { get; set; } = null!;
        public string? SignalAddress { get; set; } = null!;
        public Coordinates? SignalCoordinates { get; set; }
    }

    public class Coordinates
    {
        public double X { get; set; }
        public double Y { get; set; }
    }

    public class EventSourceResponse
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = null!;
        public int SourceType { get; set; }
    }
}
