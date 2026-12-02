using FieldEventManagementSystem.Options;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class FrontendTests
    {
        [Fact]
        public void EventUrl_builds_hash_deep_link()
        {
            var frontend = new Frontend { PublicUrl = "http://localhost:4200/" };
            var eventId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

            Assert.Equal(
                "http://localhost:4200/#/manager/event/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
                frontend.EventUrl(eventId, Frontend.ManagerRole));
            Assert.Equal(
                "http://localhost:4200/#/operator/event/aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee",
                frontend.EventUrl(eventId, Frontend.OperatorRole));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void EventUrl_is_null_when_public_url_is_missing(string? publicUrl)
        {
            var frontend = new Frontend { PublicUrl = publicUrl };

            Assert.Null(frontend.EventUrl(Guid.NewGuid(), Frontend.ManagerRole));
        }
    }
}
