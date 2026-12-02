namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    using FieldEventManagementSystem.DomainModel;

    public class PresenceChangedResponse
    {
        public Guid EmployeeId { get; set; }

        public EmployeeStatus Presence { get; set; }
    }
}
