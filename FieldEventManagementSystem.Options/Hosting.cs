namespace FieldEventManagementSystem.Options
{
    public class Hosting
    {
        public const string SectionName = "Hosting";
        public const string TestMode = "Test";
        public const string ProductionMode = "Production";

        public string Mode { get; set; } = ProductionMode;

        public bool IsTest => string.Equals(Mode, TestMode, StringComparison.OrdinalIgnoreCase);

        public bool IsProduction => string.Equals(Mode, ProductionMode, StringComparison.OrdinalIgnoreCase);

        public static Hosting Create(string? mode)
        {
            if (string.IsNullOrWhiteSpace(mode))
                throw new InvalidOperationException("Hosting:Mode is not configured. Use 'Test' or 'Production'.");

            var hosting = new Hosting { Mode = mode.Trim() };
            if (!hosting.IsTest && !hosting.IsProduction)
                throw new InvalidOperationException("Hosting:Mode must be 'Test' or 'Production'.");

            return hosting;
        }
    }
}
