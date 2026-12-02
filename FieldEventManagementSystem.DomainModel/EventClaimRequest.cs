namespace FieldEventManagementSystem.DomainModel
{
    public class EventClaimRequest
    {
        public Guid Id { get; set; }
        public Guid EventId { get; set; }
        public Guid EmployeeId { get; set; }
        public EventClaimStatus Status { get; set; } = EventClaimStatus.Pending;
        public DateTime CreatedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }
        public Guid? ResolvedByEmployeeId { get; set; }
    }
}
