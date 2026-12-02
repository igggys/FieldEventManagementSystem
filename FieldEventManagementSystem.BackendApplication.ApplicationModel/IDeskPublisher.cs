namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    public interface IDeskPublisher
    {
        Task PublishAsync(string kind, Guid? eventId = null, DeskNotify? notify = null);
    }
}
