namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.DomainModel;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.Extensions.DependencyInjection;

    public static class DatabaseInitializer
    {
        public static async Task InitializeDatabaseAsync(this WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var repository = scope.ServiceProvider.GetRequiredService<Repository>();
            var hasher = scope.ServiceProvider.GetRequiredService<Hasher>();

            await repository.EnsureDatabaseAsync();
            await SeedAsync(repository, hasher);
            await repository.SetAllEmployeesOfflineAsync();
        }

        private static async Task SeedAsync(Repository repository, Hasher hasher)
        {
            const string dispatcherEmail = "dispatcher.EventManagement@gmail.com";

            if (!await repository.AnyEmployeesAsync())
            {
                var createdAt = DateTime.UtcNow;

                var manager = new Employee
                {
                    Id = Guid.NewGuid(),
                    EmployeeType = EmployeeType.Manager,
                    Name = "מנהל המוקד",
                    Email = dispatcherEmail,
                    PhoneNumber = "+10000000001",
                    EmployeeStatus = EmployeeStatus.Offline,
                    CreatedAt = createdAt,
                    IsActive = true
                };
                hasher.HashPassword(manager, "1");

                var fieldOperator = new Employee
                {
                    Id = Guid.NewGuid(),
                    EmployeeType = EmployeeType.FieldOperator,
                    Name = "מפעיל שטח",
                    Email = "2",
                    PhoneNumber = "+10000000002",
                    EmployeeStatus = EmployeeStatus.Offline,
                    CreatedAt = createdAt,
                    IsActive = true
                };
                hasher.HashPassword(fieldOperator, "2");

                repository.AddEmployees([manager, fieldOperator]);
            }
            else
            {
                var legacyDispatcher = await repository.FindEmployeeByEmailAsync("1", CancellationToken.None);
                if (legacyDispatcher is { EmployeeType: EmployeeType.Manager })
                    legacyDispatcher.Email = dispatcherEmail;
            }

            await repository.EnsureEventSourcesAsync(
            [
                new EventSource
                {
                    Id = Guid.Parse("DCBE6324-F278-4623-A23F-A8C90E84697F"),
                    Name = "אינטרנט",
                    SourceType = SourceType.WebMessage
                },
                new EventSource
                {
                    Id = Guid.Parse("2C7FBDE9-EAB8-44F4-B496-BA4F7865E7C6"),
                    Name = "אחר",
                    SourceType = SourceType.Other
                }
            ]);

            await repository.SaveChangesAsync();
        }
    }
}
