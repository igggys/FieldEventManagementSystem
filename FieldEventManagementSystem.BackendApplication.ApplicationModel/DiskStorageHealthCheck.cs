namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using Microsoft.Extensions.Diagnostics.HealthChecks;

    public sealed class DiskStorageHealthCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var drives = DriveInfo.GetDrives().Where(drive => drive.IsReady).ToArray();
            if (drives.Length == 0)
                return Task.FromResult(HealthCheckResult.Unhealthy("No ready disks."));

            var data = new Dictionary<string, object>();
            var lines = new List<string>();
            foreach (var drive in drives)
            {
                var freeGb = BytesToGigabytes(drive.AvailableFreeSpace);
                var totalGb = BytesToGigabytes(drive.TotalSize);
                var name = drive.Name.TrimEnd('\\');
                data[name] = $"{freeGb:0.0} GB free of {totalGb:0.0} GB";
                lines.Add($"{name} {freeGb:0.0}/{totalGb:0.0} GB free");
            }

            return Task.FromResult(HealthCheckResult.Healthy(string.Join("; ", lines), data));
        }

        private static double BytesToGigabytes(long bytes) => bytes / 1_073_741_824d;
    }
}
