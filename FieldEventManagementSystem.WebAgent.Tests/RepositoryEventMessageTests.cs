using FieldEventManagementSystem.DomainModel;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class RepositoryEventMessageTests
    {
        [Fact]
        public async Task AddEventMessage_truncates_long_fields()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var eventId = Guid.NewGuid();

            var inserted = await harness.Repository.AddEventMessageIfMissingAsync(
                eventId,
                new string('T', 250),
                new string('D', 10),
                new string('A', 600),
                34.1,
                32.2,
                WebAgentHarness.WebSourceId,
                DateTime.UtcNow,
                CancellationToken.None);

            Assert.True(inserted);
            var stored = harness.Context.EventMessages.Single(item => item.EventId == eventId);
            Assert.Equal(200, stored.Title.Length);
            Assert.Equal(500, stored.Address.Length);
            Assert.Equal(EventPriority.Normal, stored.EventPriority);
        }

        [Fact]
        public async Task AddEventMessage_throws_for_unknown_source()
        {
            using var harness = new WebAgentHarness();

            await Assert.ThrowsAsync<InvalidOperationException>(() => harness.Repository.AddEventMessageIfMissingAsync(
                Guid.NewGuid(),
                "Title",
                "Description",
                "Address",
                1,
                2,
                Guid.NewGuid(),
                DateTime.UtcNow,
                CancellationToken.None));
        }
    }
}
