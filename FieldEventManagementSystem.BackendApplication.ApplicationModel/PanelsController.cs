namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PanelsController(PanelService panels) : ControllerBase
    {
        [HttpGet("Manager")]
        [Authorize(Roles = nameof(EmployeeType.Manager))]
        public async Task<IActionResult> Manager(CancellationToken cancellationToken)
        {
            return Ok(await panels.ManagerAsync(cancellationToken));
        }

        [HttpGet("FieldOperator")]
        [Authorize(Roles = nameof(EmployeeType.FieldOperator))]
        public async Task<IActionResult> FieldOperator(CancellationToken cancellationToken)
        {
            var employeeId = User.EmployeeId();
            if (employeeId is null)
                return Unauthorized();

            return Ok(await panels.FieldOperatorAsync(employeeId.Value, cancellationToken));
        }
    }
}
