namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Collections.Concurrent;
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.SignalR;
    using Microsoft.Extensions.DependencyInjection;

    public class PresenceService(IServiceScopeFactory scopes, IHubContext<PresenceHub> hub, PresenceTracker tracker)
        : IDeskMembership
    {
        private static readonly TimeSpan OfflineDelay = TimeSpan.FromSeconds(5);
        private readonly ConcurrentDictionary<Guid, CancellationTokenSource> offlineTimers = new();

        public async Task<bool> ConnectedAsync(Guid employeeId, string connectionId)
        {
            using var scope = scopes.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<Repository>();
            var employee = await repository.FindEmployeeByIdAsync(employeeId, CancellationToken.None);
            if (employee is null || !employee.IsActive)
                return false;

            await hub.Groups.AddToGroupAsync(connectionId, DeskGroups.Employee(employeeId));
            await hub.Groups.AddToGroupAsync(connectionId, DeskGroups.Role(employee.EmployeeType.ToString()));

            CancelOffline(employeeId);
            if (tracker.Add(employeeId, connectionId))
                await UpdateAsync(employeeId, EmployeeStatus.Online);

            return true;
        }

        public async Task DisconnectedAsync(Guid employeeId, string connectionId, bool immediate)
        {
            if (!tracker.Remove(employeeId, connectionId))
                return;

            if (immediate)
            {
                CancelOffline(employeeId);
                await UpdateAsync(employeeId, EmployeeStatus.Offline);
                return;
            }

            var cancellation = new CancellationTokenSource();
            CancelOffline(employeeId);
            offlineTimers[employeeId] = cancellation;
            try
            {
                await Task.Delay(OfflineDelay, cancellation.Token);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            if (!offlineTimers.TryRemove(new KeyValuePair<Guid, CancellationTokenSource>(employeeId, cancellation)))
                return;

            if (tracker.IsConnected(employeeId))
                return;

            await UpdateAsync(employeeId, EmployeeStatus.Offline);
        }

        public async Task SyncAsync(Guid employeeId, EmployeeType previousType, EmployeeType nextType, bool active)
        {
            foreach (var connectionId in tracker.List(employeeId))
            {
                if (previousType != nextType || !active)
                    await hub.Groups.RemoveFromGroupAsync(connectionId, DeskGroups.Role(previousType.ToString()));

                if (active)
                {
                    await hub.Groups.AddToGroupAsync(connectionId, DeskGroups.Employee(employeeId));
                    await hub.Groups.AddToGroupAsync(connectionId, DeskGroups.Role(nextType.ToString()));
                }
                else
                    await hub.Groups.RemoveFromGroupAsync(connectionId, DeskGroups.Employee(employeeId));
            }

            if (!active)
            {
                CancelOffline(employeeId);
                await UpdateAsync(employeeId, EmployeeStatus.Offline);
            }
        }

        private async Task UpdateAsync(Guid employeeId, EmployeeStatus status)
        {
            using var scope = scopes.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<Repository>();
            var changed = await repository.SetEmployeeStatusAsync(employeeId, status, CancellationToken.None);
            if (!changed)
                return;

            await hub.Clients.Group(DeskGroups.Managers).SendAsync("PresenceChanged", new PresenceChangedResponse
            {
                EmployeeId = employeeId,
                Presence = status
            });
        }

        private void CancelOffline(Guid employeeId)
        {
            if (offlineTimers.TryRemove(employeeId, out var cancellation))
            {
                cancellation.Cancel();
                cancellation.Dispose();
            }
        }
    }
}
