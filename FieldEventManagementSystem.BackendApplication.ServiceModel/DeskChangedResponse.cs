namespace FieldEventManagementSystem.BackendApplication.ServiceModel
{
    public class DeskChangedResponse
    {
        public string Kind { get; set; } = "event";

        public Guid? EventId { get; set; }
    }
}
