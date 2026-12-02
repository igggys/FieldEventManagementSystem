namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.DomainModel;

    public interface IDeskMembership
    {
        Task SyncAsync(Guid employeeId, EmployeeType previousType, EmployeeType nextType, bool active);
    }
}
