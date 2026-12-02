using FieldEventManagementSystem.WebAgent.ServiceModel;
using FieldEventManagementSystem.WebAgent.ServiceModel.Implementation;
using Microsoft.Extensions.Logging.Abstractions;
using NServiceBus;
using NSubstitute;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class QueryServiceTests
    {
        [Fact]
        public async Task EnsureSourceIsRegistered_throws_for_empty_id()
        {
            using var harness = new WebAgentHarness();
            var service = CreateService(harness, Substitute.For<IMessageSession>());

            var exception = await Assert.ThrowsAsync<EventSourceNotRegisteredException>(
                () => service.EnsureSourceIsRegisteredAsync(Guid.Empty, CancellationToken.None));

            Assert.Equal(Guid.Empty, exception.SourceId);
        }

        [Fact]
        public async Task EnsureSourceIsRegistered_throws_for_unknown_source()
        {
            using var harness = new WebAgentHarness();
            var service = CreateService(harness, Substitute.For<IMessageSession>());
            var sourceId = Guid.NewGuid();

            var exception = await Assert.ThrowsAsync<EventSourceNotRegisteredException>(
                () => service.EnsureSourceIsRegisteredAsync(sourceId, CancellationToken.None));

            Assert.Equal(sourceId, exception.SourceId);
        }

        [Fact]
        public async Task EnsureSourceIsRegistered_accepts_catalog_source()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var service = CreateService(harness, Substitute.For<IMessageSession>());

            await service.EnsureSourceIsRegisteredAsync(WebAgentHarness.WebSourceId, CancellationToken.None);
        }

        [Fact]
        public async Task ListEventSources_returns_registered_sources()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            harness.AddOtherSource();
            var service = CreateService(harness, Substitute.For<IMessageSession>());

            var sources = await service.ListEventSourcesAsync(CancellationToken.None);

            Assert.Equal(2, sources.Count);
            Assert.Contains(sources, item => item.Id == WebAgentHarness.WebSourceId && item.SourceType == 3);
            Assert.Contains(sources, item => item.Id == WebAgentHarness.OtherSourceId && item.SourceType == 5);
        }

        [Fact]
        public async Task SendNewEvent_queues_start_command()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var session = Substitute.For<IMessageSession>();
            var service = CreateService(harness, session);
            StartNewEventCommand? sent = null;
            session.Send(Arg.Do<object>(message => sent = message as StartNewEventCommand), Arg.Any<SendOptions>(), Arg.Any<CancellationToken>())
                .Returns(Task.CompletedTask);

            await service.SendNewEventAsync(new NewEventRequest
            {
                SourceId = WebAgentHarness.WebSourceId,
                SignalDescription = "Fire",
                SignalAddress = "Tel Aviv",
                SignalCoordinates = new Coordinates { X = 34.8, Y = 32.1 }
            }, CancellationToken.None);

            Assert.NotNull(sent);
            Assert.Equal(WebAgentHarness.WebSourceId, sent!.SourceId);
            Assert.Equal("Fire", sent.Title);
            Assert.Equal("Tel Aviv", sent.Address);
            Assert.Equal(34.8, sent.X);
            Assert.Equal(32.1, sent.Y);
            Assert.NotEqual(Guid.Empty, sent.EventId);
        }

        private static QueryService CreateService(WebAgentHarness harness, IMessageSession session)
        {
            return new QueryService(session, harness.Repository, NullLogger<QueryService>.Instance);
        }
    }
}
