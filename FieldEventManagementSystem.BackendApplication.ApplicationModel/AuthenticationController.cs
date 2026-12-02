namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/[controller]")]
    [ApiController]
    public class AuthenticationController(AuthenticationService authenticationService) : ControllerBase
    {
        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return BadRequest("Email and password are required.");

            var response = await authenticationService.LoginAsync(request, cancellationToken);
            if (response is null)
                return Unauthorized("Invalid email or password.");

            return Ok(response);
        }

        [HttpPut("Password")]
        [Authorize]
        public async Task<IActionResult> Password([FromBody] ChangeOwnPasswordRequest request, CancellationToken cancellationToken)
        {
            var employeeId = User.EmployeeId();
            if (employeeId is null)
                return Unauthorized();

            try
            {
                await authenticationService.ChangePasswordAsync(employeeId.Value, request, cancellationToken);
                return Ok();
            }
            catch (DeskException exception)
            {
                return StatusCode(exception.StatusCode, exception.Message);
            }
        }
    }
}
