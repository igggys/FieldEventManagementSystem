using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using FieldEventManagementSystem.Options;
using FieldEventManagementSystem.WebAgent.ServiceModel;

namespace FieldEventManagementSystem.WebAgent.ServiceModel.Implementation
{
    public class AddressGeocoder : IAddressGeocoder
    {
        private readonly IHttpClientFactory _httpClientFactory;

        public AddressGeocoder(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        public async Task<Coordinates> ToCoordinatesAsync(string address, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(address))
                throw new ArgumentException("Address is required.", nameof(address));

            var httpClient = _httpClientFactory.CreateClient(Nominatim.HttpClientName);
            var url = "search?format=jsonv2&limit=1&q=" + Uri.EscapeDataString(address);
            var places = await httpClient.GetFromJsonAsync<NominatimPlace[]>(url, cancellationToken);
            var place = places?.FirstOrDefault();

            if (place is null
                || !double.TryParse(place.Lat, CultureInfo.InvariantCulture, out var latitude)
                || !double.TryParse(place.Lon, CultureInfo.InvariantCulture, out var longitude))
            {
                throw new InvalidOperationException("Address could not be converted to coordinates.");
            }

            return new Coordinates { X = longitude, Y = latitude };
        }

        private sealed class NominatimPlace
        {
            [JsonPropertyName("lat")]
            public string Lat { get; set; } = null!;

            [JsonPropertyName("lon")]
            public string Lon { get; set; } = null!;
        }
    }
}
