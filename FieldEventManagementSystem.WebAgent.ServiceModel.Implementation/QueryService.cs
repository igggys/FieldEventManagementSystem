using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
using FieldEventManagementSystem.WebAgent.ServiceModel;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace FieldEventManagementSystem.WebAgent.ServiceModel.Implementation
{
    public class QueryService(IMessageSession messageSession, Repository repository, ILogger<QueryService> logger)
    {
        private readonly IMessageSession _messageSession = messageSession;

        public async Task EnsureSourceIsRegisteredAsync(Guid sourceId, CancellationToken cancellationToken)
        {
            if (sourceId == Guid.Empty
                || await repository.FindEventSourceByIdAsync(sourceId, cancellationToken) is null)
            {
                logger.LogWarning("Unregistered event source {SourceId}. Incoming event was rejected.", sourceId);
                throw new EventSourceNotRegisteredException(sourceId);
            }
        }

        public async Task<IReadOnlyList<EventSourceResponse>> ListEventSourcesAsync(CancellationToken cancellationToken)
        {
            var sources = await repository.ListEventSourcesAsync(cancellationToken);
            return sources
                .Select(item => new EventSourceResponse
                {
                    Id = item.Id,
                    Name = item.Name,
                    SourceType = (int)item.SourceType
                })
                .ToList();
        }

        public async Task SendNewEventAsync(NewEventRequest request, CancellationToken cancellationToken)
        {
            await EnsureSourceIsRegisteredAsync(request.SourceId, cancellationToken);

            var command = new StartNewEventCommand
            {
                EventId = Guid.NewGuid(),
                Title = request.SignalDescription ?? string.Empty,
                Description = request.SignalDescription ?? string.Empty,
                Address = request.SignalAddress ?? string.Empty,
                X = request.SignalCoordinates?.X,
                Y = request.SignalCoordinates?.Y,
                SourceId = request.SourceId,
                CreatedAt = DateTime.UtcNow
            };

            logger.LogInformation("Queued new event {EventId} from source {SourceId}", command.EventId, command.SourceId);
            await _messageSession.SendLocal(command, cancellationToken);
        }
    }
}
