using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
using FieldEventManagementSystem.WebAgent.ServiceModel;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace FieldEventManagementSystem.WebAgent.ServiceModel.Implementation
{
    public class PersistNewEventHandler(Repository repository, ILogger<PersistNewEventHandler> logger) : IHandleMessages<PersistNewEventCommand>
    {
        public async Task Handle(PersistNewEventCommand message, IMessageHandlerContext context)
        {
            var inserted = await repository.AddEventMessageIfMissingAsync(
                message.EventId,
                message.Title,
                message.Description,
                message.Address,
                message.X,
                message.Y,
                message.SourceId,
                message.CreatedAt,
                context.CancellationToken);

            if (inserted)
            {
                logger.LogInformation("Event {EventId} saved to the database.", message.EventId);
                return;
            }

            logger.LogInformation("Event {EventId} is already in the database. Skipping insert.", message.EventId);
        }
    }
}
