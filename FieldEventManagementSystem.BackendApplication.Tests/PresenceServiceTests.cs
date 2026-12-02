using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using FieldEventManagementSystem.DataManagement.EntityModel;
using FieldEventManagementSystem.DomainModel;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class PresenceServiceTests
    {
        [Fact]
        public async Task Connect_joins_employee_and_operator_groups()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddOperator();

            var joined = await fixture.Service.ConnectedAsync(employee.Id, "conn-1");

            Assert.True(joined);
            await AssertAdded(fixture, "conn-1", DeskGroups.Employee(employee.Id), DeskGroups.Operators);
            await fixture.Groups.DidNotReceive().AddToGroupAsync("conn-1", DeskGroups.Managers, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Connect_joins_manager_role_group()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddManager();

            var joined = await fixture.Service.ConnectedAsync(employee.Id, "conn-1");

            Assert.True(joined);
            await AssertAdded(fixture, "conn-1", DeskGroups.Employee(employee.Id), DeskGroups.Managers);
            await fixture.Groups.DidNotReceive().AddToGroupAsync("conn-1", DeskGroups.Operators, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Connect_skips_groups_when_employee_is_inactive()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddOperator(active: false);

            var joined = await fixture.Service.ConnectedAsync(employee.Id, "conn-1");

            Assert.False(joined);
            await fixture.Groups.DidNotReceiveWithAnyArgs().AddToGroupAsync(default!, default!);
        }

        [Fact]
        public async Task Connect_skips_groups_when_employee_is_unknown()
        {
            using var fixture = new PresenceFixture();

            var joined = await fixture.Service.ConnectedAsync(Guid.NewGuid(), "conn-1");

            Assert.False(joined);
            await fixture.Groups.DidNotReceiveWithAnyArgs().AddToGroupAsync(default!, default!);
        }

        [Fact]
        public async Task Role_change_leaves_old_role_and_joins_new()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddOperator();
            fixture.Tracker.Add(employee.Id, "conn-1");

            await fixture.Service.SyncAsync(
                employee.Id,
                EmployeeType.FieldOperator,
                EmployeeType.Manager,
                active: true);

            await fixture.Groups.Received().RemoveFromGroupAsync("conn-1", DeskGroups.Operators, Arg.Any<CancellationToken>());
            await AssertAdded(fixture, "conn-1", DeskGroups.Employee(employee.Id), DeskGroups.Managers);
            await fixture.Groups.DidNotReceive().RemoveFromGroupAsync(
                "conn-1",
                DeskGroups.Employee(employee.Id),
                Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Deactivation_leaves_employee_and_role_groups()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddOperator();
            fixture.Tracker.Add(employee.Id, "conn-1");

            await fixture.Service.SyncAsync(
                employee.Id,
                EmployeeType.FieldOperator,
                EmployeeType.FieldOperator,
                active: false);

            await fixture.Groups.Received().RemoveFromGroupAsync("conn-1", DeskGroups.Operators, Arg.Any<CancellationToken>());
            await fixture.Groups.Received().RemoveFromGroupAsync(
                "conn-1",
                DeskGroups.Employee(employee.Id),
                Arg.Any<CancellationToken>());
            await fixture.Groups.DidNotReceiveWithAnyArgs().AddToGroupAsync(default!, default!);
        }

        [Fact]
        public async Task Reactivation_rejoins_employee_and_role_groups()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddOperator();
            fixture.Tracker.Add(employee.Id, "conn-1");

            await fixture.Service.SyncAsync(
                employee.Id,
                EmployeeType.FieldOperator,
                EmployeeType.FieldOperator,
                active: true);

            await AssertAdded(fixture, "conn-1", DeskGroups.Employee(employee.Id), DeskGroups.Operators);
            await fixture.Groups.DidNotReceiveWithAnyArgs().RemoveFromGroupAsync(default!, default!);
        }

        [Fact]
        public async Task Sync_applies_to_every_open_connection()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddOperator();
            fixture.Tracker.Add(employee.Id, "conn-1");
            fixture.Tracker.Add(employee.Id, "conn-2");

            await fixture.Service.SyncAsync(
                employee.Id,
                EmployeeType.FieldOperator,
                EmployeeType.Manager,
                active: true);

            await AssertAdded(fixture, "conn-1", DeskGroups.Employee(employee.Id), DeskGroups.Managers);
            await AssertAdded(fixture, "conn-2", DeskGroups.Employee(employee.Id), DeskGroups.Managers);
            await fixture.Groups.Received().RemoveFromGroupAsync("conn-1", DeskGroups.Operators, Arg.Any<CancellationToken>());
            await fixture.Groups.Received().RemoveFromGroupAsync("conn-2", DeskGroups.Operators, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Sync_does_nothing_when_there_are_no_connections()
        {
            using var fixture = new PresenceFixture();
            var employee = fixture.AddOperator();

            await fixture.Service.SyncAsync(
                employee.Id,
                EmployeeType.FieldOperator,
                EmployeeType.Manager,
                active: true);

            await fixture.Groups.DidNotReceiveWithAnyArgs().AddToGroupAsync(default!, default!);
            await fixture.Groups.DidNotReceiveWithAnyArgs().RemoveFromGroupAsync(default!, default!);
        }

        private static async Task AssertAdded(PresenceFixture fixture, string connectionId, params string[] groups)
        {
            foreach (var group in groups)
                await fixture.Groups.Received().AddToGroupAsync(connectionId, group, Arg.Any<CancellationToken>());
        }

        private sealed class PresenceFixture : IDisposable
        {
            private readonly ServiceProvider provider;

            public BackendHarness Harness { get; } = new();
            public PresenceTracker Tracker { get; } = new();
            public IGroupManager Groups { get; } = Substitute.For<IGroupManager>();
            public PresenceService Service { get; }

            public PresenceFixture()
            {
                var hub = Substitute.For<IHubContext<PresenceHub>>();
                var clients = Substitute.For<IHubClients>();
                hub.Groups.Returns(Groups);
                hub.Clients.Returns(clients);
                clients.Group(Arg.Any<string>()).Returns(Substitute.For<IClientProxy>());

                var services = new ServiceCollection();
                services.AddSingleton(Harness.Repository);
                provider = services.BuildServiceProvider();
                Service = new PresenceService(provider.GetRequiredService<IServiceScopeFactory>(), hub, Tracker);
            }

            public Employee AddOperator(bool active = true)
            {
                return Harness.AddEmployee("Operator", "operator@test.com", EmployeeType.FieldOperator, active);
            }

            public Employee AddManager()
            {
                return Harness.AddManager();
            }

            public void Dispose()
            {
                provider.Dispose();
                Harness.Dispose();
            }
        }
    }
}
