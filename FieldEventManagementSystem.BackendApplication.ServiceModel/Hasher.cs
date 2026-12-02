using FieldEventManagementSystem.DomainModel;
using Microsoft.AspNetCore.Identity;

namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    public class Hasher
    {
        public void HashPassword(Employee employee, string password)
        {
            var hasher = new PasswordHasher<Employee>();
            employee.PasswordHash = hasher.HashPassword(employee, password);
        }

        public bool VerifyPassword(Employee employee, string password)
        {
            var hasher = new PasswordHasher<Employee>();
            PasswordVerificationResult result = hasher.VerifyHashedPassword(employee, employee.PasswordHash, password);
            bool ok = result != PasswordVerificationResult.Failed;
            return ok;
        }
    }
}
