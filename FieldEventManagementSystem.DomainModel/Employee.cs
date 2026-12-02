namespace FieldEventManagementSystem.DomainModel
{
    public class Employee
    {
        public Guid Id { get; set; }
        public EmployeeType EmployeeType { get; set; } = EmployeeType.Manager;
        public string Name { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public EmployeeStatus EmployeeStatus { get; set; } = EmployeeStatus.Offline;
        public DateTime CreatedAt { get; set; }
        public bool IsActive { get; set; }
    }
}
