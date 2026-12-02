namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.DataManagement.EntityModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.Extensions.Diagnostics.HealthChecks;

    public sealed class DatabaseHealthCheck : IHealthCheck
    {
        private readonly EntityModelContext _context;

        public DatabaseHealthCheck(EntityModelContext context)
        {
            _context = context;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var database = _context.Database.GetDbConnection().Database;
            var started = DateTime.UtcNow;
            try
            {
                if (!await _context.Database.CanConnectAsync(cancellationToken))
                    return HealthCheckResult.Unhealthy($"Cannot connect to database '{database}'.");

                var elapsedMs = (DateTime.UtcNow - started).TotalMilliseconds;
                var description = $"Connected to '{database}' in {elapsedMs:0} ms";
                var data = new Dictionary<string, object>
                {
                    ["database"] = database,
                    ["elapsedMs"] = Math.Round(elapsedMs, 1)
                };
                return HealthCheckResult.Healthy(description, data);
            }
            catch (Exception exception)
            {
                return HealthCheckResult.Unhealthy($"Database '{database}' is unavailable.", exception);
            }
        }
    }
}
