namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    public static class DeskGroups
    {
        public const string Managers = "role:Manager";
        public const string Operators = "role:FieldOperator";

        public static string Employee(Guid employeeId) => $"employee:{employeeId:D}";

        public static string Role(string role) => $"role:{role}";

        public static IReadOnlyList<string> Resolve(DeskNotify? notify)
        {
            var groups = new List<string> { Managers };
            if (notify?.Operators == true)
                groups.Add(Operators);
            else if (notify?.EmployeeId is Guid employeeId)
                groups.Add(Employee(employeeId));

            if (notify?.PreviousEmployeeId is Guid previous
                && previous != notify.EmployeeId)
                groups.Add(Employee(previous));

            return groups;
        }
    }
}
