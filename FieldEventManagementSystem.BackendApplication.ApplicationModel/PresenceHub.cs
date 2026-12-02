namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.IdentityModel.Tokens.Jwt;
    using System.Security.Claims;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.SignalR;

    [Authorize]
    public class PresenceHub(PresenceService presence) : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var employeeId = EmployeeId();
            if (employeeId is null)
            {
                Context.Abort();
                return;
            }

            await presence.ConnectedAsync(employeeId.Value, Context.ConnectionId);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var employeeId = EmployeeId();
            if (employeeId is not null)
                await presence.DisconnectedAsync(employeeId.Value, Context.ConnectionId, immediate: false);

            await base.OnDisconnectedAsync(exception);
        }

        public Task Leave()
        {
            var employeeId = EmployeeId();
            if (employeeId is null)
                return Task.CompletedTask;

            return presence.DisconnectedAsync(employeeId.Value, Context.ConnectionId, immediate: true);
        }

        private Guid? EmployeeId()
        {
            var value = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
            return Guid.TryParse(value, out var employeeId) ? employeeId : null;
        }
    }
}
