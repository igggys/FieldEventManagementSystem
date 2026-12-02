namespace FieldEventManagementSystem.Options
{
    public class SqlConnection
    {
        public const string SectionName = "SqlConnection";
        public string ConnectionString { get; set; } = null!;
    }
}
