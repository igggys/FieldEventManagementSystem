namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Security.Claims;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;

    public sealed class EmployeeTokenGuard(Repository repository)
    {
        public async Task<string?> RejectReasonAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
        {
            var employeeId = user.EmployeeId();
            if (employeeId is null)
                return "Employee id is missing.";

            var employee = await repository.FindEmployeeByIdAsync(employeeId.Value, cancellationToken);
            if (employee is null || !employee.IsActive)
                return "Employee is inactive.";

            var role = user.FindFirstValue(ClaimTypes.Role);
            if (!string.Equals(role, employee.EmployeeType.ToString(), StringComparison.Ordinal))
                return "Employee role has changed.";

            return null;
        }
    }
}
