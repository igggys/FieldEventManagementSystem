namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Collections.Concurrent;

    public class PresenceTracker
    {
        private readonly ConcurrentDictionary<Guid, HashSet<string>> connections = new();

        public bool Add(Guid employeeId, string connectionId)
        {
            var set = connections.GetOrAdd(employeeId, _ => new HashSet<string>());
            lock (set)
            {
                var wasOffline = set.Count == 0;
                set.Add(connectionId);
                return wasOffline;
            }
        }

        public bool Remove(Guid employeeId, string connectionId)
        {
            if (!connections.TryGetValue(employeeId, out var set))
                return false;

            lock (set)
            {
                set.Remove(connectionId);
                if (set.Count > 0)
                    return false;
            }

            connections.TryRemove(employeeId, out _);
            return true;
        }

        public bool IsConnected(Guid employeeId)
        {
            return connections.TryGetValue(employeeId, out var set) && set.Count > 0;
        }

        public IReadOnlyList<string> List(Guid employeeId)
        {
            if (!connections.TryGetValue(employeeId, out var set))
                return [];

            lock (set)
                return [.. set];
        }
    }
}
