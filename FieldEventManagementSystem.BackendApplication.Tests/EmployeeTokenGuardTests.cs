using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using FieldEventManagementSystem.DomainModel;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class EmployeeTokenGuardTests
    {
        [Fact]
        public async Task Accepts_active_employee_with_matching_role()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator();
            var guard = new EmployeeTokenGuard(harness.Repository);

            var reason = await guard.RejectReasonAsync(Principal(employee.Id, EmployeeType.FieldOperator), CancellationToken.None);

            Assert.Null(reason);
        }

        [Fact]
        public async Task Rejects_inactive_employee()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator();
            employee.IsActive = false;
            harness.Context.SaveChanges();
            var guard = new EmployeeTokenGuard(harness.Repository);

            var reason = await guard.RejectReasonAsync(Principal(employee.Id, EmployeeType.FieldOperator), CancellationToken.None);

            Assert.Equal("Employee is inactive.", reason);
        }

        [Fact]
        public async Task Rejects_when_database_role_differs_from_token()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator();
            var guard = new EmployeeTokenGuard(harness.Repository);

            var reason = await guard.RejectReasonAsync(Principal(employee.Id, EmployeeType.Manager), CancellationToken.None);

            Assert.Equal("Employee role has changed.", reason);
        }

        private static ClaimsPrincipal Principal(Guid employeeId, EmployeeType role)
        {
            return new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, employeeId.ToString()),
                new Claim(JwtRegisteredClaimNames.Sub, employeeId.ToString()),
                new Claim(ClaimTypes.Role, role.ToString())
            ], "test"));
        }
    }
}
