namespace FieldEventManagementSystem.WebAgent.ServiceModel
{
    public interface IAddressGeocoder
    {
        Task<Coordinates> ToCoordinatesAsync(string address, CancellationToken cancellationToken);
    }
}