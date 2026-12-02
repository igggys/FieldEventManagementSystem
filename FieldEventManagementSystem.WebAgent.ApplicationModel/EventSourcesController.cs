namespace FieldEventManagementSystem.WebAgent.ApplicationModel
{
    using FieldEventManagementSystem.WebAgent.ServiceModel.Implementation;
    using Microsoft.AspNetCore.Mvc;

    [Route("api/[controller]")]
    [ApiController]
    public class EventSourcesController(QueryService queryService) : ControllerBase
    {
        [HttpGet]
        public async Task<IActionResult> List(CancellationToken cancellationToken)
        {
            return Ok(await queryService.ListEventSourcesAsync(cancellationToken));
        }
    }
}
