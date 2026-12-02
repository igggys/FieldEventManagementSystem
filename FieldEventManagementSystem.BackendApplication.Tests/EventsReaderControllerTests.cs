using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using FieldEventManagementSystem.BackendApplication.ServiceModel;
using FieldEventManagementSystem.DomainModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class EventsReaderControllerTests
    {
        [Fact]
        public async Task NewEvent_publishes_when_backend_inserts()
        {
            using var harness = new BackendHarness();
            harness.AddWebSource();
            var eventId = Guid.NewGuid();
            var controller = Controller(harness);

            var result = await controller.NewEvent(Request(eventId), CancellationToken.None);

            Assert.IsType<OkResult>(result);
            await harness.Desk.Received(1).PublishAsync("event", eventId, DeskNotify.Free);
        }

        [Fact]
        public async Task NewEvent_still_publishes_when_agent_persisted_first()
        {
            using var harness = new BackendHarness();
            harness.AddWebSource();
            var eventId = Guid.NewGuid();
            await harness.Repository.AddEventMessageIfMissingAsync(
                eventId,
                "Fire",
                "Smoke",
                "Herzl 1",
                34.78,
                32.08,
                BackendHarness.WebSourceId,
                DateTime.UtcNow,
                CancellationToken.None);
            var controller = Controller(harness);

            var result = await controller.NewEvent(Request(eventId), CancellationToken.None);

            Assert.IsType<OkResult>(result);
            await harness.Desk.Received(1).PublishAsync("event", eventId, DeskNotify.Free);
        }

        private static EventsReaderController Controller(BackendHarness harness)
        {
            return new EventsReaderController(
                harness.Repository,
                harness.Desk,
                NullLogger<EventsReaderController>.Instance);
        }

        private static NewEventRequest Request(Guid eventId)
        {
            return new NewEventRequest
            {
                EventId = eventId,
                Title = "Fire",
                Description = "Smoke",
                Address = "Herzl 1",
                Coordinates = new Coordinates { X = 34.78, Y = 32.08 },
                EventSource = new EventSource { Id = BackendHarness.WebSourceId, Name = "Web" },
                CreatedAt = DateTime.UtcNow
            };
        }
    }
}
