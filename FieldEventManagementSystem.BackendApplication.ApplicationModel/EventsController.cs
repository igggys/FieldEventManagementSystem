namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class EventsController(EventDeskService desk) : ControllerBase
    {
        [HttpPost("{eventId:guid}/assign")]
        [Authorize(Roles = nameof(EmployeeType.Manager))]
        public Task<IActionResult> Assign(Guid eventId, [FromBody] AssignEventRequest request, CancellationToken cancellationToken)
        {
            return RunManagerAsync(managerId => desk.AssignAsync(eventId, request.EmployeeId, managerId, cancellationToken));
        }

        [HttpPost("{eventId:guid}/transfer")]
        [Authorize(Roles = nameof(EmployeeType.Manager))]
        public Task<IActionResult> Transfer(Guid eventId, [FromBody] AssignEventRequest request, CancellationToken cancellationToken)
        {
            return RunManagerAsync(managerId => desk.TransferAsync(eventId, request.EmployeeId, managerId, cancellationToken));
        }

        [HttpPut("{eventId:guid}/priority")]
        [Authorize(Roles = nameof(EmployeeType.Manager))]
        public Task<IActionResult> Priority(Guid eventId, [FromBody] ChangePriorityRequest request, CancellationToken cancellationToken)
        {
            return RunManagerAsync(managerId => desk.ChangePriorityAsync(eventId, request.Priority, managerId, cancellationToken));
        }

        [HttpPost("{eventId:guid}/close")]
        [Authorize(Roles = nameof(EmployeeType.Manager))]
        public Task<IActionResult> Close(Guid eventId, CancellationToken cancellationToken)
        {
            return RunManagerAsync(managerId => desk.CloseAsync(eventId, managerId, cancellationToken));
        }

        [HttpPost("{eventId:guid}/cancel")]
        [Authorize(Roles = nameof(EmployeeType.Manager))]
        public Task<IActionResult> Cancel(Guid eventId, CancellationToken cancellationToken)
        {
            return RunManagerAsync(managerId => desk.CancelAsync(eventId, managerId, cancellationToken));
        }

        [HttpPut("{eventId:guid}/status")]
        [Authorize(Roles = nameof(EmployeeType.FieldOperator))]
        public Task<IActionResult> Status(Guid eventId, [FromBody] ChangeEventStatusRequest request, CancellationToken cancellationToken)
        {
            return RunOperatorAsync(operatorId => desk.ChangeOperatorStatusAsync(eventId, request.Status, operatorId, cancellationToken));
        }

        [HttpPost("{eventId:guid}/comments")]
        [Authorize(Roles = nameof(EmployeeType.FieldOperator))]
        public Task<IActionResult> Comment(Guid eventId, [FromBody] AddEventCommentRequest request, CancellationToken cancellationToken)
        {
            return RunOperatorAsync(operatorId => desk.AddCommentAsync(eventId, request.Comment ?? string.Empty, operatorId, cancellationToken));
        }

        [HttpPost("{eventId:guid}/claims")]
        [Authorize(Roles = nameof(EmployeeType.FieldOperator))]
        public Task<IActionResult> Claim(Guid eventId, CancellationToken cancellationToken)
        {
            return RunOperatorAsync(operatorId => desk.ClaimAsync(eventId, operatorId, cancellationToken));
        }

        private Task<IActionResult> RunManagerAsync(Func<Guid, Task> action)
        {
            return RunAsync(action);
        }

        private Task<IActionResult> RunOperatorAsync(Func<Guid, Task> action)
        {
            return RunAsync(action);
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
