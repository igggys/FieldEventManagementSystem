namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.Options;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Logging;

    [Route("api/[controller]")]
    [ApiController]
    [Authorize(AuthenticationSchemes = WebAgent.AuthenticationScheme)]
    public class EventsReaderController(Repository repository, IDeskPublisher desk, ILogger<EventsReaderController> logger) : ControllerBase
    {
        [HttpPost("NewEvent")]
        public async Task<IActionResult> NewEvent([FromBody] NewEventRequest request, CancellationToken cancellationToken)
        {
            if (request.EventId == Guid.Empty)
                return BadRequest("EventId is required.");
            if (request.EventSource?.Id is not Guid sourceId || sourceId == Guid.Empty)
                return BadRequest("EventSource.Id is required.");
            if (request.Coordinates is null)
                return BadRequest("Coordinates are required.");

            try
            {
                var inserted = await repository.AddEventMessageIfMissingAsync(
                    request.EventId,
                    request.Title,
                    request.Description,
                    request.Address,
                    request.Coordinates.X,
                    request.Coordinates.Y,
                    sourceId,
                    request.CreatedAt == default ? DateTime.UtcNow : request.CreatedAt,
                    cancellationToken);

                if (inserted)
                {
                    logger.LogInformation("Event {EventId} was missing. Backend saved it.", request.EventId);
                    await desk.PublishAsync("event", request.EventId);
                }
                else
                    logger.LogInformation("Event {EventId} already exists. Backend skipped insert.", request.EventId);

                return Ok();
            }
            catch (InvalidOperationException exception)
            {
                logger.LogWarning(exception, "Event {EventId} was not saved by Backend.", request.EventId);
                return StatusCode(StatusCodes.Status403Forbidden, exception.Message);
            }
        }
    }
}
