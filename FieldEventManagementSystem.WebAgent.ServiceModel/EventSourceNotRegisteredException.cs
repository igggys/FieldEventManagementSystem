namespace FieldEventManagementSystem.WebAgent.ServiceModel
{
    public class EventSourceNotRegisteredException : Exception
    {
        public EventSourceNotRegisteredException(Guid sourceId)
            : base($"Event source '{sourceId}' is not registered.")
        {
            SourceId = sourceId;
        }

        public Guid SourceId { get; }
    }
}
