namespace FieldEventManagementSystem.DomainModel
{
    public class EventHistory
    {
        public Guid Id { get; set; }
        public Guid EventId { get; set; }
        public Guid EmployeeId { get; set; }
        public EventStatus StatusBefore { get; set; }
        public EventStatus StatusAfter { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
