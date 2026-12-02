namespace FieldEventManagementSystem.WebAgent.ApplicationModel
{
    using FieldEventManagementSystem.WebAgent.ServiceModel;
    using FieldEventManagementSystem.WebAgent.ServiceModel.Implementation;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Logging;

    [Route("api/[controller]")]
    [ApiController]
    public class EventsController(QueryService queryService, ILogger<EventsController> logger) : ControllerBase
    {
        private readonly QueryService _queryService = queryService;

        [HttpPost("NewEvent")]
        public async Task<IActionResult> NewEvent([FromBody] NewEventRequest request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.SignalDescription))
            {
                logger.LogWarning("New event rejected: description is missing. SourceId: {SourceId}", request.SourceId);
                return BadRequest("SignalDescription is required.");
            }

            if (request.SignalCoordinates is null && string.IsNullOrWhiteSpace(request.SignalAddress))
            {
                logger.LogWarning("New event rejected: location is missing. SourceId: {SourceId}", request.SourceId);
                return BadRequest("Address or coordinates are required.");
            }

            try
            {
                await _queryService.EnsureSourceIsRegisteredAsync(request.SourceId, cancellationToken);
            }
            catch (EventSourceNotRegisteredException exception)
            {
                logger.LogWarning(
                    "Unregistered event source {SourceId}. Incoming event was rejected.",
                    exception.SourceId);
                return StatusCode(StatusCodes.Status403Forbidden, "Event source is not registered.");
            }

            logger.LogInformation(
                "New event received. SourceId: {SourceId}, Address: {Address}, HasCoordinates: {HasCoordinates}",
                request.SourceId,
                request.SignalAddress,
                request.SignalCoordinates is not null);

            await _queryService.SendNewEventAsync(request, cancellationToken);
            return Ok();
        }
    }
}
