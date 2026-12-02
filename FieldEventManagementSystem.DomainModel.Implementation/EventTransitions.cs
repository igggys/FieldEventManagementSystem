namespace FieldEventManagementSystem.DomainModel.Implementation
{
    public static class EventTransitions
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

        private static readonly Dictionary<EventStatus, EventStatus[]> OperatorMoves = new()
        {
            [EventStatus.Assigned] = [EventStatus.InProgress],
            [EventStatus.InProgress] = [EventStatus.AwaitingInfo],
            [EventStatus.AwaitingInfo] = [EventStatus.InProgress]
        };

        public static bool CanMove(EventStatus from, EventStatus to) =>
            Allowed.TryGetValue(from, out var next) && next.Contains(to);

        public static bool OperatorCanMove(EventStatus from, EventStatus to) =>
            OperatorMoves.TryGetValue(from, out var next) && next.Contains(to);

        public static bool IsTerminal(EventStatus status) =>
            status is EventStatus.Closed or EventStatus.Cancelled;

        public static IReadOnlyList<EventStatus> Next(EventStatus from) =>
            Allowed.TryGetValue(from, out var next) ? next : [];
    }
}
