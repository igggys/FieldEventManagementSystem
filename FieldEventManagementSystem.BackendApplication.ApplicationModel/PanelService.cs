namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using FieldEventManagementSystem.BackendApplication.ServiceModel;
    using FieldEventManagementSystem.DataManagement.EntityModel.Implementation;
    using FieldEventManagementSystem.DomainModel;

    public class PanelService(Repository repository)
    {
        public async Task<ManagerPanelResponse> ManagerAsync(CancellationToken cancellationToken)
        {
            var snapshot = await ReadAsync(cancellationToken);
            var events = snapshot.Events.Where(item => !IsTerminal(item.Status)).ToList();
            var eventIds = events.Select(item => item.EventId).ToHashSet();

            return new ManagerPanelResponse
            {
                Operators = snapshot.Operators,
                Events = events,
                History = snapshot.History.Where(item => eventIds.Contains(item.EventId)).ToList(),
                Notices = snapshot.Notices,
                Claims = snapshot.Claims.Where(item => item.Status == EventClaimStatus.Pending).ToList()
            };
        }

        public async Task<IReadOnlyList<OperatorDetailsResponse>> OperatorsAsync(CancellationToken cancellationToken)
        {
            var panel = await ManagerAsync(cancellationToken);
            var employees = await repository.ListActiveEmployeesAsync(cancellationToken);
            var emails = employees.ToDictionary(item => item.Id, item => item.Email);
            return panel.Operators
                .Select(operatorItem => new OperatorDetailsResponse
                {
                    EmployeeId = operatorItem.EmployeeId,
                    Name = operatorItem.Name,
                    Email = emails.TryGetValue(operatorItem.EmployeeId, out var email) ? email : string.Empty,
                    Presence = operatorItem.Presence,
                    AssignedEvents = panel.Events
                        .Where(item => item.AssignedEmployeeId == operatorItem.EmployeeId)
                        .ToList()
                })
                .ToList();
        }

        public async Task<FieldOperatorPanelResponse> FieldOperatorAsync(Guid employeeId, CancellationToken cancellationToken)
        {
            var snapshot = await ReadAsync(cancellationToken);
            var events = snapshot.Events
                .Where(item => item.AssignedEmployeeId == employeeId && !IsTerminal(item.Status))
                .ToList();
            var eventIds = events.Select(item => item.EventId).ToHashSet();

            var notices = events.Select(item => new PanelNoticeResponse
            {
                Id = item.EventId,
                Text = $"שויך אליך אירוע: {item.Title}"
            }).ToList();
            notices.AddRange(snapshot.Claims
                .Where(item => item.EmployeeId == employeeId && item.Status == EventClaimStatus.Pending)
                .Select(item => new PanelNoticeResponse
                {
                    Id = item.Id,
                    Text = $"בקשה ממתינה: {item.EventTitle}"
                }));

            return new FieldOperatorPanelResponse
            {
                Events = events,
                FreeEvents = snapshot.Events
                    .Where(item => item.Status == EventStatus.Received && item.AssignedEmployeeId is null)
                    .ToList(),
                History = snapshot.History.Where(item => eventIds.Contains(item.EventId)).ToList(),
                Notices = notices
            };
        }

        private async Task<PanelSnapshot> ReadAsync(CancellationToken cancellationToken)
        {
            var employees = await repository.ListActiveEmployeesAsync(cancellationToken);
            var messages = await repository.ListEventMessagesAsync(cancellationToken);
            var history = await repository.ListEventHistoriesAsync(cancellationToken);
            var claims = await repository.ListEventClaimRequestsAsync(cancellationToken);
            var names = employees.ToDictionary(item => item.Id, item => item.Name);
            var operators = employees
                .Where(item => item.EmployeeType == EmployeeType.FieldOperator)
                .OrderBy(item => item.Name)
                .Select(item => new PanelOperatorResponse
                {
                    EmployeeId = item.Id,
                    Name = item.Name,
                    Presence = item.EmployeeStatus
                })
                .ToList();
            var operatorIds = operators.Select(item => item.EmployeeId).ToHashSet();
            var events = messages
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => ToEvent(item, names, claims, history, operatorIds))
                .ToList();

            return new PanelSnapshot(
                operators,
                events,
                ToHistory(history, names),
                ToNotices(claims, messages, names),
                ToClaims(claims, messages, names));
        }

        private static PanelEventResponse ToEvent(
            EventMessage message,
            IReadOnlyDictionary<Guid, string> names,
            IReadOnlyList<EventClaimRequest> claims,
            IReadOnlyList<EventHistory> history,
            HashSet<Guid> operatorIds)
        {
            var assignedEmployeeId = message.AssignedEmployeeId
                ?? AssignedEmployee(message, claims, history, operatorIds);
            return new PanelEventResponse
            {
                EventId = message.EventId,
                Title = message.Title,
                Description = message.Description,
                Address = message.Address,
                Priority = message.EventPriority,
                Status = message.EventStatus,
                AssignedEmployeeId = assignedEmployeeId,
                AssignedEmployeeName = assignedEmployeeId is Guid employeeId && names.TryGetValue(employeeId, out var name)
                    ? name
                    : null,
                Latitude = message.Coordinates?.Latitude,
                Longitude = message.Coordinates?.Longitude
            };
        }

        private static Guid? AssignedEmployee(
            EventMessage message,
            IReadOnlyList<EventClaimRequest> claims,
            IReadOnlyList<EventHistory> history,
            HashSet<Guid> operatorIds)
        {
            var accepted = claims
                .Where(item => item.EventId == message.EventId && item.Status == EventClaimStatus.Accepted)
                .OrderByDescending(item => item.ResolvedAt ?? item.CreatedAt)
                .FirstOrDefault();
            if (accepted is not null)
                return accepted.EmployeeId;

            if (message.EventStatus is not (EventStatus.Assigned or EventStatus.InProgress or EventStatus.AwaitingInfo))
                return null;

            return history
                .Where(item => item.EventId == message.EventId && operatorIds.Contains(item.EmployeeId))
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => (Guid?)item.EmployeeId)
                .FirstOrDefault();
        }

        private static List<PanelHistoryResponse> ToHistory(
            IReadOnlyList<EventHistory> history,
            IReadOnlyDictionary<Guid, string> names)
        {
            return history
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => new PanelHistoryResponse
                {
                    Id = item.Id,
                    EventId = item.EventId,
                    StatusBefore = item.StatusBefore,
                    StatusAfter = item.StatusAfter,
                    Comment = item.Comment,
                    EmployeeName = names.TryGetValue(item.EmployeeId, out var name) ? name : null,
                    CreatedAt = item.CreatedAt
                })
                .ToList();
        }

        private static List<PanelNoticeResponse> ToNotices(
            IReadOnlyList<EventClaimRequest> claims,
            IReadOnlyList<EventMessage> messages,
            IReadOnlyDictionary<Guid, string> names)
        {
            var titles = messages.ToDictionary(item => item.EventId, item => item.Title);
            var notices = new List<(DateTime CreatedAt, PanelNoticeResponse Notice)>();

            foreach (var message in messages.Where(item => item.EventStatus == EventStatus.Received))
            {
                notices.Add((message.CreatedAt, new PanelNoticeResponse
                {
                    Id = message.EventId,
                    Text = $"אירוע חדש: {message.Title}"
                }));
            }

            foreach (var claim in claims)
            {
                var name = names.TryGetValue(claim.EmployeeId, out var employeeName) ? employeeName : "";
                var title = titles.TryGetValue(claim.EventId, out var eventTitle) ? eventTitle : "";
                var text = claim.Status switch
                {
                    EventClaimStatus.Accepted => $"בקשה אושרה: {name}, {title}",
                    EventClaimStatus.Rejected => $"בקשה נדחתה: {name}, {title}",
                    _ => $"בקשה ממתינה: {name}, {title}"
                };
                notices.Add((claim.CreatedAt, new PanelNoticeResponse { Id = claim.Id, Text = text }));
            }

            return notices
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => item.Notice)
                .ToList();
        }

        private static List<PanelClaimResponse> ToClaims(
            IReadOnlyList<EventClaimRequest> claims,
            IReadOnlyList<EventMessage> messages,
            IReadOnlyDictionary<Guid, string> names)
        {
            var titles = messages.ToDictionary(item => item.EventId, item => item.Title);
            return claims
                .OrderByDescending(item => item.CreatedAt)
                .Select(item => new PanelClaimResponse
                {
                    Id = item.Id,
                    EventId = item.EventId,
                    EventTitle = titles.TryGetValue(item.EventId, out var title) ? title : string.Empty,
                    EmployeeId = item.EmployeeId,
                    EmployeeName = names.TryGetValue(item.EmployeeId, out var name) ? name : string.Empty,
                    Status = item.Status,
                    CreatedAt = item.CreatedAt
                })
                .ToList();
        }

        private static bool IsTerminal(EventStatus status)
        {
            return status is EventStatus.Closed or EventStatus.Cancelled;
        }

        private sealed record PanelSnapshot(
            IReadOnlyList<PanelOperatorResponse> Operators,
            IReadOnlyList<PanelEventResponse> Events,
            IReadOnlyList<PanelHistoryResponse> History,
            IReadOnlyList<PanelNoticeResponse> Notices,
            IReadOnlyList<PanelClaimResponse> Claims);
    }
}
