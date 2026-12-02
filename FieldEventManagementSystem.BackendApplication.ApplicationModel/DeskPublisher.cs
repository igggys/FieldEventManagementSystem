namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using Microsoft.AspNetCore.SignalR;

    public sealed class DeskPublisher(IHubContext<PresenceHub> hub) : IDeskPublisher
    {
        public Task PublishAsync(string kind, Guid? eventId = null)
        {
            return hub.Clients.All.SendAsync("DeskChanged", new DeskChangedResponse
            {
                Kind = kind,
                EventId = eventId
            });
        }
    }
}
