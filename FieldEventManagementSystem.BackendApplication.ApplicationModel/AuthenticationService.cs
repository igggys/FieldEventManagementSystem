namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.IdentityModel.Tokens.Jwt;
    using System.Security.Claims;
    using System.Text;
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.Options;
    using Microsoft.IdentityModel.Tokens;
    using AuthenticationOptions = FieldEventManagementSystem.Options.Authentication;

    public class AuthenticationService(
        Repository repository,
        Hasher hasher,
        IOptions<AuthenticationOptions> authentication)
    {
        public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
        {
            var email = request.Email.Trim();
            var employee = await repository.FindEmployeeByEmailAsync(email, cancellationToken);

            if (employee is null || !employee.IsActive || !hasher.VerifyPassword(employee, request.Password))
                return null;

            return CreateToken(employee);
        }

        public async Task ChangePasswordAsync(Guid employeeId, ChangeOwnPasswordRequest request, CancellationToken cancellationToken)
        {
            var current = (request.CurrentPassword ?? string.Empty);
            var next = (request.NewPassword ?? string.Empty).Trim();
            if (current.Length == 0 || next.Length == 0)
                throw new DeskException(StatusCodes.Status400BadRequest, "Current and new password are required.");

            var employee = await repository.FindEmployeeByIdAsync(employeeId, cancellationToken);
            if (employee is null || !employee.IsActive)
                throw new DeskException(StatusCodes.Status404NotFound, "Employee was not found.");
            if (!hasher.VerifyPassword(employee, current))
                throw new DeskException(StatusCodes.Status400BadRequest, "Current password is invalid.");

            hasher.HashPassword(employee, next);
            await repository.SaveChangesAsync(cancellationToken);
        }

        private LoginResponse CreateToken(Employee employee)
        {
            var settings = authentication.Value;
            var expiresAt = DateTime.UtcNow.AddMinutes(settings.TokenLifetimeMinutes);
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, employee.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, employee.Email),
                new Claim(ClaimTypes.Name, employee.Name),
                new Claim(ClaimTypes.Role, employee.EmployeeType.ToString())
            };
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SigningKey));
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: settings.Issuer,
                audience: settings.Audience,
                claims: claims,
                expires: expiresAt,
                signingCredentials: credentials);

            return new LoginResponse
            {
                AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
                ExpiresAt = expiresAt,
                EmployeeId = employee.Id,
                Name = employee.Name,
                Email = employee.Email,
                EmployeeType = employee.EmployeeType
            };
        }
    }
}
