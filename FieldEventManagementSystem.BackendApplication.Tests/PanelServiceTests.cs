namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class PanelServiceTests
    {
        [Fact]
        public async Task Manager_panel_includes_event_coordinates()
        {
            using var harness = new BackendHarness();
            harness.AddOperator();
            harness.AddReceivedEvent(latitude: 32.0853, longitude: 34.7818);
            var panel = await harness.PanelService().ManagerAsync(CancellationToken.None);

            var item = Assert.Single(panel.Events);
            Assert.Equal(32.0853, item.Latitude);
            Assert.Equal(34.7818, item.Longitude);
        }
    }
}
