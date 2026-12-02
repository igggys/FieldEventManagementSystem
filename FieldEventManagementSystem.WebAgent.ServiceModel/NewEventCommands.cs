namespace FieldEventManagementSystem.WebAgent.ServiceModel
{
    public interface IAgentCommand
    {
    }

    public class StartNewEventCommand : IAgentCommand
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Address { get; set; } = null!;
        public double? X { get; set; }
        public double? Y { get; set; }
        public Guid SourceId { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class GeocodeAddressCommand : IAgentCommand
    {
        public Guid EventId { get; set; }
        public string Address { get; set; } = null!;
    }

    public class AddressGeocodedCommand : IAgentCommand
    {
        public Guid EventId { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
    }

    public class SubmitNewEventCommand : IAgentCommand
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Address { get; set; } = null!;
        public double X { get; set; }
        public double Y { get; set; }
        public Guid SourceId { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class NewEventSubmittedCommand : IAgentCommand
    {
        public Guid EventId { get; set; }
    }

    public class NotifyDispatchersCommand : IAgentCommand
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Address { get; set; } = null!;
        public double X { get; set; }
        public double Y { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PersistNewEventCommand : IAgentCommand
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Address { get; set; } = null!;
        public double X { get; set; }
        public double Y { get; set; }
        public Guid SourceId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
