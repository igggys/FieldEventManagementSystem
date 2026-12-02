namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    using FieldEventManagementSystem.DomainModel;

    public class EmployeeAdminResponse
    {
        public Guid Id { get; set; }

        public string Name { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string PhoneNumber { get; set; } = null!;

        public EmployeeType EmployeeType { get; set; }

        public EmployeeStatus EmployeeStatus { get; set; }

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    public class CreateEmployeeRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public EmployeeType EmployeeType { get; set; }

        public string Password { get; set; } = string.Empty;
    }

    public class UpdateEmployeeRequest
    {
        public string Name { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string PhoneNumber { get; set; } = string.Empty;

        public EmployeeType EmployeeType { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class ChangeEmployeePasswordRequest
    {
        public string Password { get; set; } = string.Empty;
    }
}
