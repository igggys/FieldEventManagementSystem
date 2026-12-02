namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = nameof(EmployeeType.Manager))]
    public class ClaimsController(EventDeskService desk) : ControllerBase
    {
        [HttpPost("{claimId:guid}/accept")]
        public Task<IActionResult> Accept(Guid claimId, CancellationToken cancellationToken)
        {
            return RunAsync(managerId => desk.AcceptClaimAsync(claimId, managerId, cancellationToken));
        }

        [HttpPost("{claimId:guid}/reject")]
        public Task<IActionResult> Reject(Guid claimId, CancellationToken cancellationToken)
        {
            return RunAsync(managerId => desk.RejectClaimAsync(claimId, managerId, cancellationToken));
        }

        private async Task<IActionResult> RunAsync(Func<Guid, Task> action)
        {
            var employeeId = User.EmployeeId();
            if (employeeId is null)
                return Unauthorized();

            try
            {
                await action(employeeId.Value);
                return Ok();
            }
            catch (DeskException exception)
            {
                return StatusCode(exception.StatusCode, exception.Message);
            }
        }
    }
}
