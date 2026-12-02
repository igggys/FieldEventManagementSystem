using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using FieldEventManagementSystem.BackendApplication.ServiceModel;
using FieldEventManagementSystem.DataManagement.EntityModel;
using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
using FieldEventManagementSystem.DomainModel;
using FieldEventManagementSystem.Notification.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    internal sealed class BackendHarness : IDisposable
    {
        public static readonly Guid WebSourceId = Guid.Parse("DCBE6324-F278-4623-A23F-A8C90E84697F");

        public EntityModelContext Context { get; }
        public Repository Repository { get; }
        public Hasher Hasher { get; } = new();
        public IDeskPublisher Desk { get; } = Substitute.For<IDeskPublisher>();
        public IDeskMembership Membership { get; } = Substitute.For<IDeskMembership>();
        public IMailNotificationService Mail { get; } = Substitute.For<IMailNotificationService>();

        public BackendHarness()
        {
            var options = new DbContextOptionsBuilder<EntityModelContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            Context = new EntityModelContext(options);
            Repository = new Repository(Context);
        }

        public EventDeskService DeskService()
        {
            return new EventDeskService(
                Repository,
                Desk,
                Mail,
                new FieldEventManagementSystem.Options.Frontend { PublicUrl = "http://localhost:4200" },
                NullLogger<EventDeskService>.Instance);
        }

        public PanelService PanelService()
        {
            return new PanelService(Repository);
        }

        public EmployeesService EmployeesService()
        {
            return new EmployeesService(Repository, Hasher, Desk, Membership, NullLogger<EmployeesService>.Instance);
        }

        public AuthenticationService AuthenticationService()
        {
            return new AuthenticationService(
                Repository,
                Hasher,
                Microsoft.Extensions.Options.Options.Create(new FieldEventManagementSystem.Options.Authentication
                {
                    Issuer = "test",
                    Audience = "test",
                    SigningKey = "0123456789abcdef0123456789abcdef",
                    TokenLifetimeMinutes = 60
                }));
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

        public Employee AddManager(string email = "dispatcher@test.com")
        {
            return AddEmployee("Dispatcher", email, EmployeeType.Manager);
        }

        public Employee AddOperator(string email = "operator@test.com", string name = "Operator")
        {
            return AddEmployee(name, email, EmployeeType.FieldOperator);
        }

        public Employee AddEmployee(string name, string email, EmployeeType type, bool active = true)
        {
            var employee = new Employee
            {
                Id = Guid.NewGuid(),
                Name = name,
                Email = email,
                PhoneNumber = "+10000000000",
                EmployeeType = type,
                EmployeeStatus = EmployeeStatus.Offline,
                IsActive = active,
                CreatedAt = DateTime.UtcNow
            };
            Hasher.HashPassword(employee, "secret");
            Context.Employees.Add(employee);
            Context.SaveChanges();
            return employee;
        }

        public EventMessage AddReceivedEvent(
            string title = "Fire",
            double latitude = 32.08,
            double longitude = 34.78)
        {
            var source = Context.EventSources.SingleOrDefault(item => item.Id == WebSourceId) ?? AddWebSource();
            var message = new EventMessage
            {
                EventId = Guid.NewGuid(),
                Title = title,
                Description = "Smoke",
                Address = "Herzl 1",
                Coordinates = new GeographicCoordinates
                {
                    Latitude = latitude,
                    Longitude = longitude
                },
                EventSource = source,
                EventPriority = EventPriority.Normal,
                EventStatus = EventStatus.Received,
                CreatedAt = DateTime.UtcNow
            };
            Context.EventMessages.Add(message);
            Context.SaveChanges();
            return message;
        }

        public EventMessage AddAssignedEvent(
            Employee employee,
            EventStatus status = EventStatus.Assigned,
            string title = "Fire")
        {
            var message = AddReceivedEvent(title);
            message.AssignedEmployeeId = employee.Id;
            message.EventStatus = status;
            Context.SaveChanges();
            return message;
        }

        public void Dispose()
        {
            Context.Dispose();
        }
    }
}
