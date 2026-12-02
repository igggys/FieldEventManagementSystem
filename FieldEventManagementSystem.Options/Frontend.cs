namespace FieldEventManagementSystem.Options
{
    public class Frontend
    {
        public const string SectionName = "Frontend";
        public const string ManagerRole = "manager";
        public const string OperatorRole = "operator";

        public string? PublicUrl { get; set; }

        public string? EventUrl(Guid eventId, string role)
        {
            if (string.IsNullOrWhiteSpace(PublicUrl) || string.IsNullOrWhiteSpace(role))
                return null;

            return $"{PublicUrl.Trim().TrimEnd('/')}/#/{role.Trim()}/event/{eventId:D}";
        }
    }
}
