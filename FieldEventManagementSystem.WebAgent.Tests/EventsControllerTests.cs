using FieldEventManagementSystem.WebAgent.ApplicationModel;
using FieldEventManagementSystem.WebAgent.ServiceModel;
using FieldEventManagementSystem.WebAgent.ServiceModel.Implementation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NServiceBus;
using NSubstitute;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class EventsControllerTests
    {
        [Fact]
        public async Task NewEvent_returns_403_for_unregistered_source()
        {
            using var harness = new WebAgentHarness();
            var controller = CreateController(harness);

            var result = await controller.NewEvent(new NewEventRequest
            {
                SourceId = Guid.NewGuid(),
                SignalDescription = "Accident",
                SignalAddress = "Tel Aviv"
            }, CancellationToken.None);

            var status = Assert.IsType<ObjectResult>(result);
            Assert.Equal(403, status.StatusCode);
        }

        [Fact]
        public async Task NewEvent_returns_400_when_description_is_missing()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var controller = CreateController(harness);

            var result = await controller.NewEvent(new NewEventRequest
            {
                SourceId = WebAgentHarness.WebSourceId,
                SignalAddress = "Tel Aviv"
            }, CancellationToken.None);

            var status = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal(400, status.StatusCode);
        }

        [Fact]
        public async Task NewEvent_returns_400_when_location_is_missing()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var controller = CreateController(harness);

            var result = await controller.NewEvent(new NewEventRequest
            {
                SourceId = WebAgentHarness.WebSourceId,
                SignalDescription = "No location"
            }, CancellationToken.None);

            var status = Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal(400, status.StatusCode);
        }

        [Fact]
        public async Task NewEvent_returns_ok_and_queues_command()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var session = Substitute.For<IMessageSession>();
            session.Send(Arg.Any<object>(), Arg.Any<SendOptions>(), Arg.Any<CancellationToken>())
                .Returns(Task.CompletedTask);
            var controller = CreateController(harness, session);

            var result = await controller.NewEvent(new NewEventRequest
            {
                SourceId = WebAgentHarness.WebSourceId,
                SignalDescription = "Accident",
                SignalCoordinates = new Coordinates { X = 34.7, Y = 32.0 }
            }, CancellationToken.None);

            Assert.IsType<OkResult>(result);
            await session.Received(1).Send(Arg.Any<StartNewEventCommand>(), Arg.Any<SendOptions>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task EventSources_returns_catalog()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var query = new QueryService(
                Substitute.For<IMessageSession>(),
                harness.Repository,
                NullLogger<QueryService>.Instance);
            var controller = new EventSourcesController(query);

            var result = await controller.List(CancellationToken.None);

            var ok = Assert.IsType<OkObjectResult>(result);
            var sources = Assert.IsAssignableFrom<IReadOnlyList<EventSourceResponse>>(ok.Value);
            Assert.Single(sources);
            Assert.Equal(WebAgentHarness.WebSourceId, sources[0].Id);
        }

        private static EventsController CreateController(WebAgentHarness harness, IMessageSession? session = null)
        {
            var query = new QueryService(
                session ?? Substitute.For<IMessageSession>(),
                harness.Repository,
                NullLogger<QueryService>.Instance);
            return new EventsController(query, NullLogger<EventsController>.Instance);
        }
    }
}
