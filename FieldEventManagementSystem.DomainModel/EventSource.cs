namespace FieldEventManagementSystem.DomainModel
{
    public class EventSource
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = null!;
        public SourceType SourceType { get; set; }
    }
}
