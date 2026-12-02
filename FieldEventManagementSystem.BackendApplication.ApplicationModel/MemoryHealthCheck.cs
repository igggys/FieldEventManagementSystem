namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Runtime.InteropServices;
    using Microsoft.Extensions.Diagnostics.HealthChecks;

    public sealed class MemoryHealthCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            if (!TryReadPhysicalMemory(out var total, out var available, out var load))
                return Task.FromResult(HealthCheckResult.Unhealthy("Physical memory is not available."));

            var totalGb = BytesToGigabytes(total);
            var availableGb = BytesToGigabytes(available);
            var description = $"{availableGb:0.0} GB available of {totalGb:0.0} GB ({load}% in use)";
            var data = new Dictionary<string, object>
            {
                ["totalGb"] = Math.Round(totalGb, 1),
                ["availableGb"] = Math.Round(availableGb, 1),
                ["inUsePercent"] = load
            };

            return Task.FromResult(HealthCheckResult.Healthy(description, data));
        }

        private static bool TryReadPhysicalMemory(out ulong total, out ulong available, out uint load)
        {
            if (OperatingSystem.IsWindows())
            {
                var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
                if (GlobalMemoryStatusEx(ref status))
                {
                    total = status.TotalPhys;
                    available = status.AvailPhys;
                    load = status.MemoryLoad;
                    return true;
                }
            }

            var memory = GC.GetGCMemoryInfo();
            total = (ulong)memory.TotalAvailableMemoryBytes;
            available = total > (ulong)memory.MemoryLoadBytes
                ? total - (ulong)memory.MemoryLoadBytes
                : 0;
            load = total == 0 ? 0 : (uint)Math.Min(100, memory.MemoryLoadBytes * 100 / memory.TotalAvailableMemoryBytes);
            return total > 0;
        }

        private static double BytesToGigabytes(ulong bytes) => bytes / 1_073_741_824d;

        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatusEx
        {
            public uint Length;
            public uint MemoryLoad;
            public ulong TotalPhys;
            public ulong AvailPhys;
            public ulong TotalPageFile;
            public ulong AvailPageFile;
            public ulong TotalVirtual;
            public ulong AvailVirtual;
            public ulong AvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);
    }
}
