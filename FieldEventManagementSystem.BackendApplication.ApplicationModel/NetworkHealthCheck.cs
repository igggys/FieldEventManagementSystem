namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Net.NetworkInformation;
    using Microsoft.Extensions.Diagnostics.HealthChecks;

    public sealed class NetworkHealthCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var connections = NetworkInterface.GetAllNetworkInterfaces()
                .Where(IsActiveConnection)
                .Select(Describe)
                .ToArray();

            if (connections.Length == 0)
                return Task.FromResult(HealthCheckResult.Unhealthy("No active network connection."));

            var data = connections.ToDictionary(item => item.Name, item => (object)item.Details);
            return Task.FromResult(HealthCheckResult.Healthy(string.Join("; ", connections.Select(item => item.Details)), data));
        }

        private static bool IsActiveConnection(NetworkInterface networkInterface)
        {
            return networkInterface.OperationalStatus == OperationalStatus.Up
                && networkInterface.NetworkInterfaceType is not NetworkInterfaceType.Loopback and not NetworkInterfaceType.Tunnel;
        }

        private static (string Name, string Details) Describe(NetworkInterface networkInterface)
        {
            var speedMbps = networkInterface.Speed > 0 ? $"{networkInterface.Speed / 1_000_000} Mbps" : "speed unknown";
            return (networkInterface.Name, $"{networkInterface.Name} {networkInterface.NetworkInterfaceType} {speedMbps}");
        }
    }
}
