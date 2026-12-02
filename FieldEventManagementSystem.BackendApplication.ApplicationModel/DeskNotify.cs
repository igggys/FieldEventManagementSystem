namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    public sealed class DeskNotify
    {
        public bool Operators { get; init; }

        public Guid? EmployeeId { get; init; }

        public Guid? PreviousEmployeeId { get; init; }

        public static DeskNotify Free { get; } = new() { Operators = true };

        public static DeskNotify Technician(Guid employeeId, Guid? previousEmployeeId = null) => new()
        {
            EmployeeId = employeeId,
            PreviousEmployeeId = previousEmployeeId
        };

        public static DeskNotify FreeAndTechnician(Guid employeeId) => new()
        {
            Operators = true,
            EmployeeId = employeeId
        };
    }
}
