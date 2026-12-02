using FieldEventManagementSystem.WebAgent.ServiceModel;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace FieldEventManagementSystem.WebAgent.ServiceModel.Implementation
{
    public class GeocodeAddressHandler(IAddressGeocoder geocoder, ILogger<GeocodeAddressHandler> logger) : IHandleMessages<GeocodeAddressCommand>
    {
        private readonly IAddressGeocoder _geocoder = geocoder;

        public async Task Handle(GeocodeAddressCommand message, IMessageHandlerContext context)
        {
            logger.LogInformation("Geocoding address for event {EventId}: {Address}", message.EventId, message.Address);
            try
            {
                var coordinates = await _geocoder.ToCoordinatesAsync(message.Address, context.CancellationToken);
                logger.LogInformation(
                    "Geocoded event {EventId} to {X}, {Y}",
                    message.EventId,
                    coordinates.X,
                    coordinates.Y);
                await context.SendLocal(new AddressGeocodedCommand
                {
                    EventId = message.EventId,
                    X = coordinates.X,
                    Y = coordinates.Y
                });
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Failed to geocode address for event {EventId}: {Address}", message.EventId, message.Address);
                throw;
            }
        }
    }
}
