namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = nameof(EmployeeType.Manager))]
    public class EmployeesController(EmployeesService employees) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> List(CancellationToken cancellationToken)
        {
            return Ok(await employees.ListAsync(cancellationToken));
        }

        [HttpPost]
        public Task<IActionResult> Create([FromBody] CreateEmployeeRequest request, CancellationToken cancellationToken)
        {
            return RunAsync(() => employees.CreateAsync(request, cancellationToken));
        }

        [HttpPut("{employeeId:guid}")]
        public Task<IActionResult> Update(Guid employeeId, [FromBody] UpdateEmployeeRequest request, CancellationToken cancellationToken)
        {
            return RunAsync(() => employees.UpdateAsync(employeeId, request, cancellationToken));
        }

        [HttpPut("{employeeId:guid}/password")]
        public Task<IActionResult> Password(Guid employeeId, [FromBody] ChangeEmployeePasswordRequest request, CancellationToken cancellationToken)
        {
            return RunAsync(async () =>
            {
                await employees.SetPasswordAsync(employeeId, request, cancellationToken);
                return (object?)null;
            });
        }

        private async Task<IActionResult> RunAsync<T>(Func<Task<T>> action)
        {
            try
            {
                var result = await action();
                return result is null ? Ok() : Ok(result);
            }
            catch (DeskException exception)
            {
                return StatusCode(exception.StatusCode, exception.Message);
            }
        }
    }
}
