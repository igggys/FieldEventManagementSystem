namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    using FieldEventManagementSystem.DomainModel;

    public class PanelOperatorResponse
    {
        public Guid EmployeeId { get; set; }

        public string Name { get; set; } = null!;

        public EmployeeStatus Presence { get; set; }
    }

    public class PanelEventResponse
    {
        public Guid EventId { get; set; }

        public string Title { get; set; } = null!;

        public string Description { get; set; } = null!;

        public string Address { get; set; } = null!;

        public EventPriority Priority { get; set; }

        public EventStatus Status { get; set; }

        public Guid? AssignedEmployeeId { get; set; }

        public string? AssignedEmployeeName { get; set; }

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }
    }

    public class PanelHistoryResponse
    {
        public Guid Id { get; set; }

        public Guid EventId { get; set; }

        public EventStatus StatusBefore { get; set; }

        public EventStatus StatusAfter { get; set; }

        public string? Comment { get; set; }

        public string? EmployeeName { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class PanelNoticeResponse
    {
        public Guid Id { get; set; }

        public string Text { get; set; } = null!;
    }

    public class ManagerPanelResponse
    {
        public IReadOnlyList<PanelOperatorResponse> Operators { get; set; } = [];

        public IReadOnlyList<PanelEventResponse> Events { get; set; } = [];

        public IReadOnlyList<PanelHistoryResponse> History { get; set; } = [];

        public IReadOnlyList<PanelNoticeResponse> Notices { get; set; } = [];

        public IReadOnlyList<PanelClaimResponse> Claims { get; set; } = [];
    }

    public class FieldOperatorPanelResponse
    {
        public IReadOnlyList<PanelEventResponse> Events { get; set; } = [];

        public IReadOnlyList<PanelEventResponse> FreeEvents { get; set; } = [];

        public IReadOnlyList<PanelHistoryResponse> History { get; set; } = [];

        public IReadOnlyList<PanelNoticeResponse> Notices { get; set; } = [];
    }
}
