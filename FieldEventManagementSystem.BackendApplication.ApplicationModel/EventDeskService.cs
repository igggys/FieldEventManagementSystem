namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.DomainModel;
    using FieldEventManagementSystem.DomainModel.Implementation;
    using FieldEventManagementSystem.Notification.Mail;
    using FieldEventManagementSystem.Options;
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.Logging;

    public class EventDeskService(
        Repository repository,
        IDeskPublisher desk,
        IMailNotificationService mail,
        Frontend frontend,
        ILogger<EventDeskService> logger)
    {
        public async Task AssignAsync(Guid eventId, Guid operatorId, Guid managerId, CancellationToken cancellationToken)
        {
            var message = await LoadEventAsync(eventId, cancellationToken);
            EnsureNotTerminal(message);
            if (message.AssignedEmployeeId is not null || !EventTransitions.CanMove(message.EventStatus, EventStatus.Assigned))
                throw new DeskException(StatusCodes.Status409Conflict, "Event is not available for assignment.");

            var employee = await LoadOperatorAsync(operatorId, cancellationToken);
            await AssignToOperatorAsync(message, employee, managerId, EventStatus.Assigned, null, cancellationToken);
            logger.LogInformation("Event {EventId} assigned to {EmployeeId} by manager {ManagerId}.", eventId, operatorId, managerId);
            await desk.PublishAsync("event", eventId, DeskNotify.FreeAndTechnician(operatorId));
        }

        public async Task TransferAsync(Guid eventId, Guid operatorId, Guid managerId, CancellationToken cancellationToken)
        {
            var message = await LoadEventAsync(eventId, cancellationToken);
            EnsureNotTerminal(message);
            if (message.AssignedEmployeeId is null)
                throw new DeskException(StatusCodes.Status409Conflict, "Event is not assigned.");
            if (message.AssignedEmployeeId == operatorId)
                throw new DeskException(StatusCodes.Status409Conflict, "Event is already assigned to this operator.");

            var previous = message.AssignedEmployeeId.Value;
            var employee = await LoadOperatorAsync(operatorId, cancellationToken);
            var comment = $"Transferred to {employee.Name}";
            await AssignToOperatorAsync(message, employee, managerId, message.EventStatus, comment, cancellationToken);
            logger.LogInformation("Event {EventId} transferred to {EmployeeId} by manager {ManagerId}.", eventId, operatorId, managerId);
            await desk.PublishAsync("event", eventId, DeskNotify.Technician(operatorId, previous));
        }

        public async Task ChangePriorityAsync(Guid eventId, EventPriority priority, Guid managerId, CancellationToken cancellationToken)
        {
            if (priority is not (EventPriority.Low or EventPriority.Normal or EventPriority.High))
                throw new DeskException(StatusCodes.Status400BadRequest, "Priority is invalid.");

            var message = await LoadEventAsync(eventId, cancellationToken);
            EnsureNotTerminal(message);
            if (message.EventPriority == priority)
                return;

            var before = message.EventStatus;
            message.EventPriority = priority;
            AddHistory(message.EventId, managerId, before, before, $"Priority changed to {priority}");
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Event {EventId} priority set to {Priority} by manager {ManagerId}.", eventId, priority, managerId);
            await desk.PublishAsync("event", eventId, AssignedNotify(message));
        }

        public async Task CloseAsync(Guid eventId, Guid managerId, CancellationToken cancellationToken)
        {
            await FinishAsync(eventId, EventStatus.Closed, managerId, cancellationToken);
        }

        public async Task CancelAsync(Guid eventId, Guid managerId, CancellationToken cancellationToken)
        {
            await FinishAsync(eventId, EventStatus.Cancelled, managerId, cancellationToken);
        }

        public async Task ChangeOperatorStatusAsync(Guid eventId, EventStatus status, Guid operatorId, CancellationToken cancellationToken)
        {
            var message = await LoadAssignedToAsync(eventId, operatorId, cancellationToken);
            if (!EventTransitions.OperatorCanMove(message.EventStatus, status))
                throw new DeskException(StatusCodes.Status409Conflict, "This status change is not allowed.");

            var before = message.EventStatus;
            message.EventStatus = status;
            AddHistory(message.EventId, operatorId, before, status, null);
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Event {EventId} status {Before} -> {After} by operator {EmployeeId}.", eventId, before, status, operatorId);
            await desk.PublishAsync("event", eventId, DeskNotify.Technician(operatorId));
        }

        public async Task AddCommentAsync(Guid eventId, string comment, Guid operatorId, CancellationToken cancellationToken)
        {
            comment = comment.Trim();
            if (comment.Length == 0)
                throw new DeskException(StatusCodes.Status400BadRequest, "Comment is required.");
            if (comment.Length > 2000)
                comment = comment[..2000];

            var message = await LoadAssignedToAsync(eventId, operatorId, cancellationToken);
            AddHistory(message.EventId, operatorId, message.EventStatus, message.EventStatus, comment);
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Event {EventId} comment added by operator {EmployeeId}.", eventId, operatorId);
            await desk.PublishAsync("event", eventId, DeskNotify.Technician(operatorId));
        }

        public async Task ClaimAsync(Guid eventId, Guid operatorId, CancellationToken cancellationToken)
        {
            var message = await LoadEventAsync(eventId, cancellationToken);
            EnsureNotTerminal(message);
            if (message.EventStatus != EventStatus.Received || message.AssignedEmployeeId is not null)
                throw new DeskException(StatusCodes.Status409Conflict, "Event is not free.");

            await LoadOperatorAsync(operatorId, cancellationToken);
            if (await repository.FindPendingClaimAsync(eventId, operatorId, cancellationToken) is not null)
                throw new DeskException(StatusCodes.Status409Conflict, "A pending claim already exists.");

            repository.AddEventClaimRequest(new EventClaimRequest
            {
                Id = Guid.NewGuid(),
                EventId = eventId,
                EmployeeId = operatorId,
                Status = EventClaimStatus.Pending,
                CreatedAt = DateTime.UtcNow
            });
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Event {EventId} claimed by operator {EmployeeId}.", eventId, operatorId);
            await desk.PublishAsync("claim", eventId, DeskNotify.Technician(operatorId));
        }

        public async Task AcceptClaimAsync(Guid claimId, Guid managerId, CancellationToken cancellationToken)
        {
            var claim = await LoadPendingClaimAsync(claimId, cancellationToken);
            var message = await LoadEventAsync(claim.EventId, cancellationToken);
            EnsureNotTerminal(message);
            if (message.EventStatus != EventStatus.Received || message.AssignedEmployeeId is not null)
                throw new DeskException(StatusCodes.Status409Conflict, "Event is not available for assignment.");

            var employee = await LoadOperatorAsync(claim.EmployeeId, cancellationToken);
            await AssignToOperatorAsync(message, employee, managerId, EventStatus.Assigned, null, cancellationToken);
            logger.LogInformation("Claim {ClaimId} accepted. Event {EventId} assigned to {EmployeeId}.", claimId, claim.EventId, claim.EmployeeId);
            await desk.PublishAsync("event", claim.EventId, DeskNotify.FreeAndTechnician(claim.EmployeeId));
        }

        public async Task RejectClaimAsync(Guid claimId, Guid managerId, CancellationToken cancellationToken)
        {
            var claim = await LoadPendingClaimAsync(claimId, cancellationToken);
            claim.Status = EventClaimStatus.Rejected;
            claim.ResolvedAt = DateTime.UtcNow;
            claim.ResolvedByEmployeeId = managerId;
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Claim {ClaimId} rejected by manager {ManagerId}.", claimId, managerId);
            await desk.PublishAsync("claim", claim.EventId, DeskNotify.Technician(claim.EmployeeId));
        }

        private async Task FinishAsync(Guid eventId, EventStatus status, Guid managerId, CancellationToken cancellationToken)
        {
            var message = await LoadEventAsync(eventId, cancellationToken);
            if (!EventTransitions.CanMove(message.EventStatus, status))
                throw new DeskException(StatusCodes.Status409Conflict, "This status change is not allowed.");
            var before = message.EventStatus;
            message.EventStatus = status;
            AddHistory(message.EventId, managerId, before, status, null);
            await repository.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Event {EventId} set to {Status} by manager {ManagerId}.", eventId, status, managerId);
            await desk.PublishAsync("event", eventId, AssignedNotify(message));
        }

        private async Task AssignToOperatorAsync(
            EventMessage message,
            Employee employee,
            Guid actorId,
            EventStatus statusAfter,
            string? comment,
            CancellationToken cancellationToken)
        {
            var before = message.EventStatus;
            message.AssignedEmployeeId = employee.Id;
            message.EventStatus = statusAfter;
            AddHistory(message.EventId, actorId, before, statusAfter, comment);

            var pending = await repository.ListPendingClaimsForEventAsync(message.EventId, cancellationToken);
            foreach (var claim in pending)
            {
                claim.ResolvedAt = DateTime.UtcNow;
                claim.ResolvedByEmployeeId = actorId;
                claim.Status = claim.EmployeeId == employee.Id
                    ? EventClaimStatus.Accepted
                    : EventClaimStatus.Rejected;
            }

            await repository.SaveChangesAsync(cancellationToken);
            await NotifyOperatorAssignedAsync(employee, message, cancellationToken);
        }

        private async Task NotifyOperatorAssignedAsync(Employee employee, EventMessage message, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(employee.Email) || !employee.Email.Contains('@'))
            {
                logger.LogWarning(
                    "Event {EventId}: operator {Name} has no mail address. Assignment mail skipped.",
                    message.EventId,
                    employee.Name);
                return;
            }

            var subject = string.IsNullOrWhiteSpace(message.Title)
                ? "שויך אליך אירוע"
                : $"שויך אליך אירוע — {message.Title}";
            var body = $"""
                שויך אליך אירוע במערכת.

                מזהה: {message.EventId}
                כותרת: {message.Title}
                תיאור: {message.Description}
                כתובת: {message.Address}
                קואורדינטות: {message.Coordinates?.Longitude}, {message.Coordinates?.Latitude}
                סטטוס: {message.EventStatus}
                {OperatorLink(message.EventId)}
                """.TrimEnd();
            try
            {
                await mail.SendAsync(employee.Email.Trim(), subject, body, false, cancellationToken);
                logger.LogInformation("Event {EventId}: assignment mail queued to {Email}.", message.EventId, employee.Email);
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Event {EventId}: assignment mail to {Email} failed.", message.EventId, employee.Email);
            }
        }

        private string OperatorLink(Guid eventId)
        {
            var url = frontend.EventUrl(eventId, Frontend.OperatorRole);
            return url is null
                ? string.Empty
                : $"""

                לפתיחה ישירה במערכת:
                {url}
                """;
        }

        private static DeskNotify AssignedNotify(EventMessage message)
        {
            return message.AssignedEmployeeId is Guid employeeId
                ? DeskNotify.Technician(employeeId)
                : DeskNotify.Free;
        }

        private async Task<EventMessage> LoadEventAsync(Guid eventId, CancellationToken cancellationToken)
        {
            return await repository.FindEventMessageAsync(eventId, cancellationToken)
                ?? throw new DeskException(StatusCodes.Status404NotFound, "Event was not found.");
        }

        private async Task<EventMessage> LoadAssignedToAsync(Guid eventId, Guid operatorId, CancellationToken cancellationToken)
        {
            var message = await LoadEventAsync(eventId, cancellationToken);
            EnsureNotTerminal(message);
            if (message.AssignedEmployeeId != operatorId)
                throw new DeskException(StatusCodes.Status403Forbidden, "Event is not assigned to this operator.");
            return message;
        }

        private async Task<Employee> LoadOperatorAsync(Guid employeeId, CancellationToken cancellationToken)
        {
            var employee = await repository.FindEmployeeByIdAsync(employeeId, cancellationToken);
            if (employee is null || !employee.IsActive || employee.EmployeeType != EmployeeType.FieldOperator)
                throw new DeskException(StatusCodes.Status400BadRequest, "Field operator was not found.");
            return employee;
        }

        private async Task<EventClaimRequest> LoadPendingClaimAsync(Guid claimId, CancellationToken cancellationToken)
        {
            var claim = await repository.FindClaimRequestAsync(claimId, cancellationToken);
            if (claim is null)
                throw new DeskException(StatusCodes.Status404NotFound, "Claim was not found.");
            if (claim.Status != EventClaimStatus.Pending)
                throw new DeskException(StatusCodes.Status409Conflict, "Claim is already resolved.");
            return claim;
        }

        private void AddHistory(Guid eventId, Guid employeeId, EventStatus before, EventStatus after, string? comment)
        {
            repository.AddEventHistory(new EventHistory
            {
                Id = Guid.NewGuid(),
                EventId = eventId,
                EmployeeId = employeeId,
                StatusBefore = before,
                StatusAfter = after,
                Comment = comment,
                CreatedAt = DateTime.UtcNow
            });
        }

        private static void EnsureNotTerminal(EventMessage message)
        {
            if (EventTransitions.IsTerminal(message.EventStatus))
                throw new DeskException(StatusCodes.Status409Conflict, "Event is already closed.");
        }
    }
}
