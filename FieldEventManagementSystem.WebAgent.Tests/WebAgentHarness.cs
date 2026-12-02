using FieldEventManagementSystem.DataManagement.EntityModel;
using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
using FieldEventManagementSystem.DomainModel;
using Microsoft.EntityFrameworkCore;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    internal sealed class WebAgentHarness : IDisposable
    {
        public static readonly Guid WebSourceId = Guid.Parse("DCBE6324-F278-4623-A23F-A8C90E84697F");
        public static readonly Guid OtherSourceId = Guid.Parse("2C7FBDE9-EAB8-44F4-B496-BA4F7865E7C6");

        public EntityModelContext Context { get; }
        public Repository Repository { get; }

        public WebAgentHarness()
        {
            var options = new DbContextOptionsBuilder<EntityModelContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            Context = new EntityModelContext(options);
            Repository = new Repository(Context);
        }

        public EventSource AddWebSource()
        {
            var source = new EventSource
            {
                Id = WebSourceId,
                Name = "אינטרנט",
                SourceType = SourceType.WebMessage
            };
            Context.EventSources.Add(source);
            Context.SaveChanges();
            return source;
        }

        public EventSource AddOtherSource()
        {
            var source = new EventSource
            {
                Id = OtherSourceId,
                Name = "אחר",
                SourceType = SourceType.Other
            };
            Context.EventSources.Add(source);
            Context.SaveChanges();
            return source;
        }

        public Employee AddDispatcher(string email = "dispatcher@test.com", bool active = true)
        {
            var employee = new Employee
            {
                Id = Guid.NewGuid(),
                Name = "Dispatcher",
                Email = email,
                PasswordHash = "hash",
                PhoneNumber = "0500000000",
                EmployeeType = EmployeeType.Manager,
                EmployeeStatus = EmployeeStatus.Online,
                IsActive = active,
                CreatedAt = DateTime.UtcNow
            };
            Context.Employees.Add(employee);
            Context.SaveChanges();
            return employee;
        }

        public void Dispose()
        {
            Context.Dispose();
        }
    }
}
