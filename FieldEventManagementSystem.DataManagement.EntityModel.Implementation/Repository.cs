namespace FieldEventManagementSystem.DataManagement.EntityModel.Implementation
{
    using FieldEventManagementSystem.DataManagement.EntityModel;
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Infrastructure;
    using Microsoft.EntityFrameworkCore.Storage;

    public class Repository(EntityModelContext context)
    {
        public async Task EnsureDatabaseAsync()
        {
            var creator = context.Database.GetService<IRelationalDatabaseCreator>();

            if (!await creator.ExistsAsync())
                await creator.CreateAsync();

            if (!await creator.HasTablesAsync())
                await creator.CreateTablesAsync();

            await EnsureAssignedEmployeeColumnAsync();
        }

        private async Task EnsureAssignedEmployeeColumnAsync()
        {
            await context.Database.ExecuteSqlRawAsync("""
                IF COL_LENGTH('dbo.EventMessages', 'AssignedEmployeeId') IS NULL
                BEGIN
                    ALTER TABLE dbo.EventMessages ADD AssignedEmployeeId uniqueidentifier NULL;
                    ALTER TABLE dbo.EventMessages ADD CONSTRAINT FK_EventMessages_Employees_AssignedEmployeeId
                        FOREIGN KEY (AssignedEmployeeId) REFERENCES dbo.Employees(Id);
                END
                """);
        }

        public Task<Employee?> FindEmployeeByEmailAsync(string email, CancellationToken cancellationToken)
        {
            return context.Employees.SingleOrDefaultAsync(item => item.Email == email, cancellationToken);
        }

        public Task<bool> AnyEmployeesAsync()
        {
            return context.Employees.AnyAsync();
        }

        public void AddEmployees(IEnumerable<Employee> employees)
        {
            context.Employees.AddRange(employees);
        }

        public Task<bool> AnyEventSourcesAsync()
        {
            return context.EventSources.AnyAsync();
        }

        public void AddEventSources(IEnumerable<EventSource> eventSources)
        {
            context.EventSources.AddRange(eventSources);
        }

        public Task<List<EventSource>> ListEventSourcesAsync(CancellationToken cancellationToken)
        {
            return context.EventSources.AsNoTracking()
                .OrderBy(item => item.SourceType)
                .ToListAsync(cancellationToken);
        }

        public Task<EventSource?> FindEventSourceByIdAsync(Guid sourceId, CancellationToken cancellationToken)
        {
            return context.EventSources.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == sourceId, cancellationToken);
        }

        public async Task EnsureEventSourcesAsync(IReadOnlyList<EventSource> catalog)
        {
            var existing = await context.EventSources.ToListAsync();
            var keepIds = catalog.Select(item => item.Id).ToHashSet();
            var extras = existing.Where(item => !keepIds.Contains(item.Id)).ToList();

            if (extras.Count > 0)
            {
                var fallback = catalog.FirstOrDefault(item => item.SourceType == SourceType.Other) ?? catalog[0];
                var fallbackEntity = existing.FirstOrDefault(item => item.Id == fallback.Id);
                if (fallbackEntity is null)
                {
                    context.EventSources.Add(fallback);
                    fallbackEntity = fallback;
                }

                var extraIds = extras.Select(item => item.Id).ToList();
                var messages = await context.EventMessages
                    .Where(message => extraIds.Contains(EF.Property<Guid>(message, "EventSourceId")))
                    .ToListAsync();
                foreach (var message in messages)
                    message.EventSource = fallbackEntity;

                context.EventSources.RemoveRange(extras);
            }

            foreach (var source in catalog)
            {
                var row = existing.FirstOrDefault(item => item.Id == source.Id);
                if (row is null)
                {
                    if (context.Entry(source).State == EntityState.Detached)
                        context.EventSources.Add(source);
                    continue;
                }

                row.Name = source.Name;
                row.SourceType = source.SourceType;
            }
        }

        public Task<List<Employee>> ListEmployeesAsync(CancellationToken cancellationToken)
        {
            return context.Employees.AsNoTracking()
                .OrderBy(item => item.Name)
                .ToListAsync(cancellationToken);
        }

        public Task<int> CountActiveManagersAsync(CancellationToken cancellationToken)
        {
            return context.Employees.CountAsync(
                item => item.IsActive && item.EmployeeType == EmployeeType.Manager,
                cancellationToken);
        }

        public void AddEmployee(Employee employee)
        {
            context.Employees.Add(employee);
        }

        public Task<List<Employee>> ListActiveEmployeesAsync(CancellationToken cancellationToken)
        {
            return context.Employees.AsNoTracking()
                .Where(item => item.IsActive)
                .ToListAsync(cancellationToken);
        }

        public Task<List<Employee>> ListActiveDispatchersAsync(CancellationToken cancellationToken)
        {
            return context.Employees.AsNoTracking()
                .Where(item => item.IsActive && item.EmployeeType == EmployeeType.Manager)
                .ToListAsync(cancellationToken);
        }

        public Task<List<EventMessage>> ListEventMessagesAsync(CancellationToken cancellationToken)
        {
            return context.EventMessages.AsNoTracking().ToListAsync(cancellationToken);
        }

        public async Task<bool> AddEventMessageIfMissingAsync(
            Guid eventId,
            string title,
            string description,
            string address,
            double longitude,
            double latitude,
            Guid sourceId,
            DateTime createdAt,
            CancellationToken cancellationToken)
        {
            if (await context.EventMessages.AnyAsync(item => item.EventId == eventId, cancellationToken))
                return false;

            var source = await context.EventSources.SingleOrDefaultAsync(item => item.Id == sourceId, cancellationToken)
                ?? throw new InvalidOperationException($"Event source {sourceId} is not registered.");

            var message = new EventMessage
            {
                EventId = eventId,
                Title = Truncate(title, 200),
                Description = Truncate(description, 4000),
                Address = Truncate(address, 500),
                Coordinates = new GeographicCoordinates
                {
                    Longitude = longitude,
                    Latitude = latitude
                },
                EventSource = source,
                EventPriority = EventPriority.Normal,
                EventStatus = EventStatus.Received,
                CreatedAt = createdAt
            };
            context.EventMessages.Add(message);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException)
            {
                context.Entry(message).State = EntityState.Detached;
                if (await context.EventMessages.AnyAsync(item => item.EventId == eventId, cancellationToken))
                    return false;

                throw;
            }
        }

        private static string Truncate(string? value, int maxLength)
        {
            value ??= string.Empty;
            return value.Length <= maxLength ? value : value[..maxLength];
        }

        public Task<List<EventHistory>> ListEventHistoriesAsync(CancellationToken cancellationToken)
        {
            return context.EventHistories.AsNoTracking().ToListAsync(cancellationToken);
        }

        public Task<List<EventClaimRequest>> ListEventClaimRequestsAsync(CancellationToken cancellationToken)
        {
            return context.EventClaimRequests.AsNoTracking().ToListAsync(cancellationToken);
        }

        public Task<EventMessage?> FindEventMessageAsync(Guid eventId, CancellationToken cancellationToken)
        {
            return context.EventMessages.SingleOrDefaultAsync(item => item.EventId == eventId, cancellationToken);
        }

        public Task<Employee?> FindEmployeeByIdAsync(Guid employeeId, CancellationToken cancellationToken)
        {
            return context.Employees.SingleOrDefaultAsync(item => item.Id == employeeId, cancellationToken);
        }

        public Task<EventClaimRequest?> FindClaimRequestAsync(Guid claimId, CancellationToken cancellationToken)
        {
            return context.EventClaimRequests.SingleOrDefaultAsync(item => item.Id == claimId, cancellationToken);
        }

        public Task<EventClaimRequest?> FindPendingClaimAsync(Guid eventId, Guid employeeId, CancellationToken cancellationToken)
        {
            return context.EventClaimRequests.SingleOrDefaultAsync(
                item => item.EventId == eventId
                    && item.EmployeeId == employeeId
                    && item.Status == EventClaimStatus.Pending,
                cancellationToken);
        }

        public Task<List<EventClaimRequest>> ListPendingClaimsForEventAsync(Guid eventId, CancellationToken cancellationToken)
        {
            return context.EventClaimRequests
                .Where(item => item.EventId == eventId && item.Status == EventClaimStatus.Pending)
                .ToListAsync(cancellationToken);
        }

        public void AddEventHistory(EventHistory history)
        {
            context.EventHistories.Add(history);
        }

        public void AddEventClaimRequest(EventClaimRequest claim)
        {
            context.EventClaimRequests.Add(claim);
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken)
        {
            return context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> SetEmployeeStatusAsync(Guid employeeId, EmployeeStatus status, CancellationToken cancellationToken)
        {
            var employee = await context.Employees.SingleOrDefaultAsync(item => item.Id == employeeId, cancellationToken);
            if (employee is null || employee.EmployeeStatus == status)
                return false;

            employee.EmployeeStatus = status;
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }

        public async Task SetAllEmployeesOfflineAsync()
        {
            var employees = await context.Employees
                .Where(item => item.EmployeeStatus != EmployeeStatus.Offline)
                .ToListAsync();
            if (employees.Count == 0)
                return;

            foreach (var employee in employees)
                employee.EmployeeStatus = EmployeeStatus.Offline;

            await context.SaveChangesAsync();
        }

        public Task SaveChangesAsync()
        {
            return context.SaveChangesAsync();
        }
    }
}
