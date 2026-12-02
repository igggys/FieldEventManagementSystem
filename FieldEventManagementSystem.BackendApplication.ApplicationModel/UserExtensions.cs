namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.IdentityModel.Tokens.Jwt;
    using System.Security.Claims;

    internal static class UserExtensions
    {
        public static Guid? EmployeeId(this ClaimsPrincipal user)
        {
            var value = user.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(value, out var employeeId) ? employeeId : null;
        }
    }
}
