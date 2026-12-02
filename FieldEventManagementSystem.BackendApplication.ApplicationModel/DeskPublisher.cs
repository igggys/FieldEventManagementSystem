namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using Microsoft.AspNetCore.SignalR;

    public sealed class DeskPublisher(IHubContext<PresenceHub> hub) : IDeskPublisher
    {
        public Task PublishAsync(string kind, Guid? eventId = null, DeskNotify? notify = null)
        {
            var groups = DeskGroups.Resolve(notify);
            return hub.Clients.Groups(groups).SendAsync("DeskChanged", new DeskChangedResponse
            {
                Kind = kind,
                EventId = eventId
            });
        }
    }
}
