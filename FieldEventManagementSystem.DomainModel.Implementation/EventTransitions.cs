namespace FieldEventManagementSystem.DomainModel.Implementation
{
    public class EventTransitions
    {
        private static readonly Dictionary<EventStatus, EventStatus[]> Allowed = new()
        {
            [EventStatus.Received] = [EventStatus.Assigned, EventStatus.Closed, EventStatus.Cancelled],
            [EventStatus.Assigned] = [EventStatus.InProgress, EventStatus.Closed, EventStatus.Cancelled],
            [EventStatus.InProgress] = [EventStatus.AwaitingInfo, EventStatus.Closed, EventStatus.Cancelled],
            [EventStatus.AwaitingInfo] = [EventStatus.InProgress, EventStatus.Closed, EventStatus.Cancelled],
            [EventStatus.Closed] = [],
            [EventStatus.Cancelled] = []
        };
        public static bool CanMove(EventStatus from, EventStatus to) =>
            Allowed.TryGetValue(from, out var next) && next.Contains(to);
    }
}
