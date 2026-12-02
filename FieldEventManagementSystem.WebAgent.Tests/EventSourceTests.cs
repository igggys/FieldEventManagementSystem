using FieldEventManagementSystem.DomainModel;
using Microsoft.EntityFrameworkCore;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class EventSourceTests
    {
        [Fact]
        public void SourceType_is_not_unique()
        {
            using var harness = new WebAgentHarness();
            var entity = harness.Context.Model.FindEntityType(typeof(EventSource));

            Assert.NotNull(entity);
            Assert.DoesNotContain(
                entity!.GetIndexes(),
                index => index.IsUnique
                    && index.Properties.Count == 1
                    && index.Properties[0].Name == nameof(EventSource.SourceType));
        }

        [Fact]
        public async Task Can_register_two_sources_of_the_same_type()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            harness.Context.EventSources.Add(new EventSource
            {
                Id = Guid.NewGuid(),
                Name = "פורטל שני",
                SourceType = SourceType.WebMessage
            });

            await harness.Context.SaveChangesAsync();

            Assert.Equal(2, harness.Context.EventSources.Count(item => item.SourceType == SourceType.WebMessage));
        }

        [Fact]
        public async Task EnsureEventSources_keeps_extra_sources()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var extra = new EventSource
            {
                Id = Guid.NewGuid(),
                Name = "WhatsApp",
                SourceType = SourceType.WhatsappMessage
            };
            harness.Context.EventSources.Add(extra);
            await harness.Context.SaveChangesAsync();

            await harness.Repository.EnsureEventSourcesAsync(
            [
                new EventSource
                {
                    Id = WebAgentHarness.WebSourceId,
                    Name = "אינטרנט",
                    SourceType = SourceType.WebMessage
                }
            ]);
            await harness.Context.SaveChangesAsync();

            Assert.Contains(harness.Context.EventSources, item => item.Id == extra.Id);
        }
    }
}
