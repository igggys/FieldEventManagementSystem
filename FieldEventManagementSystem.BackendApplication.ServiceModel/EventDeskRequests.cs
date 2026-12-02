namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    using FieldEventManagementSystem.DomainModel;

    public class AssignEventRequest
    {
        public Guid EmployeeId { get; set; }
    }

    public class ChangePriorityRequest
    {
        public EventPriority Priority { get; set; }
    }

    public class ChangeEventStatusRequest
    {
        public EventStatus Status { get; set; }
    }

    public class AddEventCommentRequest
    {
        public string Comment { get; set; } = string.Empty;
    }

    public class PanelClaimResponse
    {
        public Guid Id { get; set; }

        public Guid EventId { get; set; }

        public string EventTitle { get; set; } = null!;

        public Guid EmployeeId { get; set; }

        public string EmployeeName { get; set; } = null!;

        public EventClaimStatus Status { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class OperatorDetailsResponse
    {
        public Guid EmployeeId { get; set; }

        public string Name { get; set; } = null!;

        public string Email { get; set; } = null!;

        public EmployeeStatus Presence { get; set; }

        public IReadOnlyList<PanelEventResponse> AssignedEvents { get; set; } = [];
    }
}
