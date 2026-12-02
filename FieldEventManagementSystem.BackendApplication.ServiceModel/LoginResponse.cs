namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    using FieldEventManagementSystem.DomainModel;

    public class LoginResponse
    {
        public string AccessToken { get; set; } = null!;

        public DateTime ExpiresAt { get; set; }

        public Guid EmployeeId { get; set; }

        public string Name { get; set; } = null!;

        public string Email { get; set; } = null!;

        public EmployeeType EmployeeType { get; set; }
    }
}
