using FieldEventManagementSystem.WebAgent.ServiceModel;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace FieldEventManagementSystem.WebAgent.ServiceModel.Implementation
{
    public class NewEventSaga(ILogger<NewEventSaga> logger) : Saga<NewEventSagaData>,
        IAmStartedByMessages<StartNewEventCommand>,
        IHandleMessages<AddressGeocodedCommand>,
        IHandleMessages<NewEventSubmittedCommand>
    {
        public async Task Handle(StartNewEventCommand message, IMessageHandlerContext context)
        {
            Data.EventId = message.EventId;
            Data.Title = message.Title;
            Data.Description = message.Description;
            Data.Address = message.Address;
            Data.SourceId = message.SourceId;
            Data.CreatedAt = message.CreatedAt;

            if (message.X is not null && message.Y is not null)
            {
                Data.X = message.X.Value;
                Data.Y = message.Y.Value;
                logger.LogInformation("Event {EventId} already has coordinates. Skipping geocoding.", Data.EventId);
                await DispatchInParallel(context);
                return;
            }

            logger.LogInformation("Event {EventId} needs geocoding. Address: {Address}", Data.EventId, Data.Address);
            await context.SendLocal(new GeocodeAddressCommand
            {
                EventId = Data.EventId,
                Address = Data.Address
            });
        }

        public async Task Handle(AddressGeocodedCommand message, IMessageHandlerContext context)
        {
            Data.X = message.X;
            Data.Y = message.Y;
            logger.LogInformation("Event {EventId} geocoded to {X}, {Y}.", Data.EventId, Data.X, Data.Y);
            await DispatchInParallel(context);
        }

        public Task Handle(NewEventSubmittedCommand message, IMessageHandlerContext context)
        {
            logger.LogInformation("Event {EventId} submitted to backend. Saga completed.", message.EventId);
            MarkAsComplete();
            return Task.CompletedTask;
        }

        protected override void ConfigureHowToFindSaga(SagaPropertyMapper<NewEventSagaData> mapper)
        {
            mapper.MapSaga(saga => saga.EventId)
                .ToMessage<StartNewEventCommand>(message => message.EventId)
                .ToMessage<AddressGeocodedCommand>(message => message.EventId)
                .ToMessage<NewEventSubmittedCommand>(message => message.EventId);
        }

        private async Task DispatchInParallel(IMessageHandlerContext context)
        {
            logger.LogInformation(
                "Event {EventId}: persisting, sending to backend and notifying dispatchers in parallel.",
                Data.EventId);
            await Task.WhenAll(
                context.SendLocal(PersistCommand()),
                context.SendLocal(SubmitCommand()),
                context.SendLocal(NotifyCommand()));
        }

        private SubmitNewEventCommand SubmitCommand()
        {
            return new SubmitNewEventCommand
            {
                EventId = Data.EventId,
                Title = Data.Title,
                Description = Data.Description,
                Address = Data.Address,
                X = Data.X,
                Y = Data.Y,
                SourceId = Data.SourceId,
                CreatedAt = Data.CreatedAt
            };
        }

        private NotifyDispatchersCommand NotifyCommand()
        {
            return new NotifyDispatchersCommand
            {
                EventId = Data.EventId,
                Title = Data.Title,
                Description = Data.Description,
                Address = Data.Address,
                X = Data.X,
                Y = Data.Y,
                CreatedAt = Data.CreatedAt
            };
        }

        private PersistNewEventCommand PersistCommand()
        {
            return new PersistNewEventCommand
            {
                EventId = Data.EventId,
                Title = Data.Title,
                Description = Data.Description,
                Address = Data.Address,
                X = Data.X,
                Y = Data.Y,
                SourceId = Data.SourceId,
                CreatedAt = Data.CreatedAt
            };
        }
    }

    public class NewEventSagaData : ContainSagaData
    {
        public Guid EventId { get; set; }
        public string Title { get; set; } = null!;
        public string Description { get; set; } = null!;
        public string Address { get; set; } = null!;
        public double X { get; set; }
        public double Y { get; set; }
        public Guid SourceId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
