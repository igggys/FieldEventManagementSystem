using System.Net.Http.Json;
using FieldEventManagementSystem.Options;
using FieldEventManagementSystem.WebAgent.ServiceModel;
using Microsoft.Extensions.Logging;
using NServiceBus;

namespace FieldEventManagementSystem.WebAgent.ServiceModel.Implementation
{
    public class SubmitNewEventHandler(IHttpClientFactory httpClientFactory, ILogger<SubmitNewEventHandler> logger) : IHandleMessages<SubmitNewEventCommand>
    {
        private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;

        public async Task Handle(SubmitNewEventCommand message, IMessageHandlerContext context)
        {
            logger.LogInformation("Submitting event {EventId} to backend", message.EventId);
            var client = _httpClientFactory.CreateClient(Backend.HttpClientName);
            var body = new BackendNewEventRequest
            {
                EventId = message.EventId,
                Title = message.Title,
                Description = message.Description,
                Address = message.Address,
                Coordinates = new Coordinates { X = message.X, Y = message.Y },
                EventSource = new EventSource
                {
                    Id = message.SourceId,
                    Name = string.Empty
                },
                CreatedAt = message.CreatedAt
            };

            using var response = await client.PostAsJsonAsync("api/EventsReader/NewEvent", body, context.CancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogError(
                    "Backend rejected event {EventId} with status {StatusCode}",
                    message.EventId,
                    (int)response.StatusCode);
            }

            response.EnsureSuccessStatusCode();
            logger.LogInformation("Backend accepted event {EventId}", message.EventId);
            await context.SendLocal(new NewEventSubmittedCommand { EventId = message.EventId });
        }
    }
}
