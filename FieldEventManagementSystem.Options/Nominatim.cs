namespace FieldEventManagementSystem.Options
{
    public class Nominatim
    {
        public const string SectionName = "Nominatim";
        public const string HttpClientName = "Nominatim";
        public string BaseAddress { get; set; } = null!;
        public string UserAgent { get; set; } = null!;
    }
}
