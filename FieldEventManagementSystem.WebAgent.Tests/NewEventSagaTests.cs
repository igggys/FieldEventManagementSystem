using FieldEventManagementSystem.WebAgent.ServiceModel;
using FieldEventManagementSystem.WebAgent.ServiceModel.Implementation;
using Microsoft.Extensions.Logging.Abstractions;
using NServiceBus.Testing;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class NewEventSagaTests
    {
        [Fact]
        public async Task Start_with_coordinates_dispatches_persist_submit_and_notify()
        {
            var saga = CreateSaga();
            var eventId = Guid.NewGuid();
            var sourceId = Guid.NewGuid();
            var createdAt = DateTime.UtcNow;

            var result = await saga.Handle(new StartNewEventCommand
            {
                EventId = eventId,
                Title = "Fire",
                Description = "Fire",
                Address = "Haifa",
                X = 34.98,
                Y = 32.82,
                SourceId = sourceId,
                CreatedAt = createdAt
            });

            Assert.False(result.Completed);
            Assert.Null(result.FindSentMessage<GeocodeAddressCommand>());

            var persist = result.FindSentMessage<PersistNewEventCommand>();
            var submit = result.FindSentMessage<SubmitNewEventCommand>();
            var notify = result.FindSentMessage<NotifyDispatchersCommand>();
            Assert.NotNull(persist);
            Assert.NotNull(submit);
            Assert.NotNull(notify);
            Assert.Equal(eventId, persist!.EventId);
            Assert.Equal(sourceId, persist.SourceId);
            Assert.Equal(34.98, persist.X);
            Assert.Equal(32.82, persist.Y);
            Assert.Equal("Haifa", notify!.Address);
            Assert.Equal(createdAt, submit!.CreatedAt);
        }

        [Fact]
        public async Task Start_without_coordinates_requests_geocoding()
        {
            var saga = CreateSaga();
            var eventId = Guid.NewGuid();

            var result = await saga.Handle(new StartNewEventCommand
            {
                EventId = eventId,
                Title = "Noise",
                Description = "Noise",
                Address = "Jerusalem",
                SourceId = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            });

            Assert.False(result.Completed);
            var geocode = result.FindSentMessage<GeocodeAddressCommand>();
            Assert.NotNull(geocode);
            Assert.Equal(eventId, geocode!.EventId);
            Assert.Equal("Jerusalem", geocode.Address);
            Assert.Null(result.FindSentMessage<SubmitNewEventCommand>());
        }

        [Fact]
        public async Task Address_geocoded_then_dispatches_and_completes_after_backend()
        {
            var saga = CreateSaga();
            var eventId = Guid.NewGuid();

            var start = await saga.Handle(new StartNewEventCommand
            {
                EventId = eventId,
                Title = "Water",
                Description = "Water",
                Address = "Eilat",
                SourceId = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow
            });

            Assert.False(start.Completed);
            Assert.NotNull(start.FindSentMessage<GeocodeAddressCommand>());

            var geocoded = await saga.Handle(new AddressGeocodedCommand
            {
                EventId = eventId,
                X = 34.95,
                Y = 29.55
            });

            Assert.False(geocoded.Completed);
            Assert.Equal(34.95, geocoded.FindSentMessage<PersistNewEventCommand>()!.X);
            Assert.Equal(29.55, geocoded.FindSentMessage<SubmitNewEventCommand>()!.Y);

            var completed = await saga.Handle(new NewEventSubmittedCommand { EventId = eventId });
            Assert.True(completed.Completed);
        }

        private static TestableSaga<NewEventSaga, NewEventSagaData> CreateSaga()
        {
            return new TestableSaga<NewEventSaga, NewEventSagaData>(
                () => new NewEventSaga(NullLogger<NewEventSaga>.Instance));
        }
    }
}
