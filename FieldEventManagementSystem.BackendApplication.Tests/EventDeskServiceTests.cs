using FieldEventManagementSystem.BackendApplication.ApplicationModel;
using FieldEventManagementSystem.DomainModel;
using NSubstitute;

namespace FieldEventManagementSystem.BackendApplication.Tests
{
    public class EventDeskServiceTests
    {
        [Fact]
        public async Task Assign_sets_operator_queues_mail_and_publishes()
        {
            using var harness = new BackendHarness();
            var manager = harness.AddManager();
            var employee = harness.AddOperator("operator@field.test");
            var message = harness.AddReceivedEvent();
            var desk = harness.DeskService();

            await desk.AssignAsync(message.EventId, employee.Id, manager.Id, CancellationToken.None);

            var stored = harness.Context.EventMessages.Single(item => item.EventId == message.EventId);
            Assert.Equal(employee.Id, stored.AssignedEmployeeId);
            Assert.Equal(EventStatus.Assigned, stored.EventStatus);
            await harness.Mail.Received(1).SendAsync(
                "operator@field.test",
                Arg.Any<string>(),
                Arg.Is<string>(body =>
                    body.Contains(message.EventId.ToString())
                    && body.Contains($"#/operator/event/{message.EventId:D}")),
                false,
                Arg.Any<CancellationToken>());
            await harness.Desk.Received(1).PublishAsync(
                "event",
                message.EventId,
                Arg.Is<DeskNotify>(notify => notify != null && notify.Operators && notify.EmployeeId == employee.Id));
        }

        [Fact]
        public async Task Assign_skips_mail_when_operator_email_has_no_at()
        {
            using var harness = new BackendHarness();
            var manager = harness.AddManager();
            var employee = harness.AddOperator("2");
            var message = harness.AddReceivedEvent();
            var desk = harness.DeskService();

            await desk.AssignAsync(message.EventId, employee.Id, manager.Id, CancellationToken.None);

            await harness.Mail.DidNotReceive().SendAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<bool>(),
                Arg.Any<CancellationToken>());
            await harness.Desk.Received(1).PublishAsync(
                "event",
                message.EventId,
                Arg.Is<DeskNotify>(notify => notify != null && notify.Operators && notify.EmployeeId == employee.Id));
        }

        [Fact]
        public async Task Assign_rejects_event_that_is_not_free()
        {
            using var harness = new BackendHarness();
            var manager = harness.AddManager();
            var first = harness.AddOperator("first@field.test", "First");
            var second = harness.AddOperator("second@field.test", "Second");
            var message = harness.AddReceivedEvent();
            var desk = harness.DeskService();
            await desk.AssignAsync(message.EventId, first.Id, manager.Id, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DeskException>(
                () => desk.AssignAsync(message.EventId, second.Id, manager.Id, CancellationToken.None));

            Assert.Equal(409, error.StatusCode);
        }

        [Fact]
        public async Task Operator_may_move_assigned_to_in_progress()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator();
            var message = harness.AddAssignedEvent(employee);
            var desk = harness.DeskService();

            await desk.ChangeOperatorStatusAsync(message.EventId, EventStatus.InProgress, employee.Id, CancellationToken.None);

            var stored = harness.Context.EventMessages.Single(item => item.EventId == message.EventId);
            Assert.Equal(EventStatus.InProgress, stored.EventStatus);
            var history = Assert.Single(harness.Context.EventHistories);
            Assert.Equal(EventStatus.Assigned, history.StatusBefore);
            Assert.Equal(EventStatus.InProgress, history.StatusAfter);
            Assert.Equal(employee.Id, history.EmployeeId);
        }

        [Fact]
        public async Task Operator_cannot_skip_to_awaiting_info()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator();
            var message = harness.AddAssignedEvent(employee);
            var desk = harness.DeskService();

            var error = await Assert.ThrowsAsync<DeskException>(
                () => desk.ChangeOperatorStatusAsync(message.EventId, EventStatus.AwaitingInfo, employee.Id, CancellationToken.None));

            Assert.Equal(409, error.StatusCode);
            Assert.Equal(EventStatus.Assigned, harness.Context.EventMessages.Single().EventStatus);
        }

        [Fact]
        public async Task Operator_cannot_close()
        {
            using var harness = new BackendHarness();
            var employee = harness.AddOperator();
            var message = harness.AddAssignedEvent(employee, EventStatus.InProgress);
            var desk = harness.DeskService();

            var error = await Assert.ThrowsAsync<DeskException>(
                () => desk.ChangeOperatorStatusAsync(message.EventId, EventStatus.Closed, employee.Id, CancellationToken.None));

            Assert.Equal(409, error.StatusCode);
        }

        [Fact]
        public async Task Manager_may_close_from_received()
        {
            using var harness = new BackendHarness();
            var manager = harness.AddManager();
            var message = harness.AddReceivedEvent();
            var desk = harness.DeskService();

            await desk.CloseAsync(message.EventId, manager.Id, CancellationToken.None);

            var stored = harness.Context.EventMessages.Single();
            Assert.Equal(EventStatus.Closed, stored.EventStatus);
            var history = Assert.Single(harness.Context.EventHistories);
            Assert.Equal(EventStatus.Received, history.StatusBefore);
            Assert.Equal(EventStatus.Closed, history.StatusAfter);
            Assert.Equal(manager.Id, history.EmployeeId);
        }

        [Fact]
        public async Task Manager_cannot_close_an_already_closed_event()
        {
            using var harness = new BackendHarness();
            var manager = harness.AddManager();
            var message = harness.AddReceivedEvent();
            var desk = harness.DeskService();
            await desk.CloseAsync(message.EventId, manager.Id, CancellationToken.None);

            var error = await Assert.ThrowsAsync<DeskException>(
                () => desk.CloseAsync(message.EventId, manager.Id, CancellationToken.None));

            Assert.Equal(409, error.StatusCode);
        }
    }
}
