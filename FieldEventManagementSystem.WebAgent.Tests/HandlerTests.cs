using System.Net;
using FieldEventManagementSystem.DomainModel;
using FieldEventManagementSystem.Notification.Mail;
using FieldEventManagementSystem.Options;
using FieldEventManagementSystem.WebAgent.ServiceModel;
using FieldEventManagementSystem.WebAgent.ServiceModel.Implementation;
using Microsoft.Extensions.Logging.Abstractions;
using NServiceBus.Testing;
using NSubstitute;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    public class HandlerTests
    {
        [Fact]
        public async Task Persist_inserts_event_once()
        {
            using var harness = new WebAgentHarness();
            harness.AddWebSource();
            var handler = new PersistNewEventHandler(harness.Repository, NullLogger<PersistNewEventHandler>.Instance);
            var eventId = Guid.NewGuid();
            var command = new PersistNewEventCommand
            {
                EventId = eventId,
                Title = "Fire",
                Description = "Fire in the street",
                Address = "Tel Aviv",
                X = 34.78,
                Y = 32.08,
                SourceId = WebAgentHarness.WebSourceId,
                CreatedAt = DateTime.UtcNow
            };

            await handler.Handle(command, new TestableMessageHandlerContext());
            await handler.Handle(command, new TestableMessageHandlerContext());

            var stored = harness.Context.EventMessages.Single(item => item.EventId == eventId);
            Assert.Equal("Fire", stored.Title);
            Assert.Equal(34.78, stored.Coordinates.Longitude);
            Assert.Equal(32.08, stored.Coordinates.Latitude);
            Assert.Equal(EventStatus.Received, stored.EventStatus);
        }

        [Fact]
        public async Task Notify_sends_mail_only_to_active_dispatchers_with_email()
        {
            using var harness = new WebAgentHarness();
            harness.AddDispatcher("anna@test.com");
            harness.AddDispatcher("1");
            harness.AddDispatcher("inactive@test.com", active: false);
            var handler = new NotifyDispatchersHandler(
                harness.Repository,
                EnabledMail(),
                new Frontend { PublicUrl = "http://localhost:4200" },
                NullLogger<NotifyDispatchersHandler>.Instance);
            var context = new TestableMessageHandlerContext();
            var eventId = Guid.NewGuid();

            await handler.Handle(new NotifyDispatchersCommand
            {
                EventId = eventId,
                Title = "Fire",
                Description = "Fire",
                Address = "Haifa",
                X = 1,
                Y = 2,
                CreatedAt = DateTime.UtcNow
            }, context);

            var mail = context.SentMessages.Select(item => item.Message).OfType<SendMailCommand>().ToList();
            Assert.Single(mail);
            Assert.Equal("anna@test.com", mail[0].To);
            Assert.Contains("Fire", mail[0].Subject);
            Assert.Contains($"http://localhost:4200/#/manager/event/{eventId:D}", mail[0].Body);
        }

        [Fact]
        public async Task Notify_skips_mail_when_notifications_are_disabled()
        {
            using var harness = new WebAgentHarness();
            harness.AddDispatcher("anna@test.com");
            var handler = new NotifyDispatchersHandler(
                harness.Repository,
                new Mail(),
                new Frontend(),
                NullLogger<NotifyDispatchersHandler>.Instance);
            var context = new TestableMessageHandlerContext();

            await handler.Handle(new NotifyDispatchersCommand
            {
                EventId = Guid.NewGuid(),
                Title = "Fire",
                Description = "Fire",
                Address = "Haifa",
                X = 1,
                Y = 2,
                CreatedAt = DateTime.UtcNow
            }, context);

            Assert.Empty(context.SentMessages);
        }

        [Fact]
        public async Task Submit_posts_to_backend_and_signals_saga()
        {
            var stub = new StubHttpMessageHandler { StatusCode = HttpStatusCode.OK };
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Backend.HttpClientName).Returns(new HttpClient(stub)
            {
                BaseAddress = new Uri("https://backend.test/")
            });
            var handler = new SubmitNewEventHandler(factory, NullLogger<SubmitNewEventHandler>.Instance);
            var context = new TestableMessageHandlerContext();
            var eventId = Guid.NewGuid();

            await handler.Handle(new SubmitNewEventCommand
            {
                EventId = eventId,
                Title = "Fire",
                Description = "Fire",
                Address = "Haifa",
                X = 34.9,
                Y = 32.8,
                SourceId = WebAgentHarness.WebSourceId,
                CreatedAt = DateTime.UtcNow
            }, context);

            Assert.NotNull(stub.LastRequest);
            Assert.Equal(HttpMethod.Post, stub.LastRequest!.Method);
            Assert.Equal("/api/EventsReader/NewEvent", stub.LastRequest.RequestUri!.AbsolutePath);
            var submitted = context.SentMessages.Select(item => item.Message).OfType<NewEventSubmittedCommand>().Single();
            Assert.Equal(eventId, submitted.EventId);
        }

        [Fact]
        public async Task Submit_throws_when_backend_rejects()
        {
            var stub = new StubHttpMessageHandler { StatusCode = HttpStatusCode.InternalServerError };
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Backend.HttpClientName).Returns(new HttpClient(stub)
            {
                BaseAddress = new Uri("https://backend.test/")
            });
            var handler = new SubmitNewEventHandler(factory, NullLogger<SubmitNewEventHandler>.Instance);

            await Assert.ThrowsAsync<HttpRequestException>(() => handler.Handle(new SubmitNewEventCommand
            {
                EventId = Guid.NewGuid(),
                Title = "Fire",
                Description = "Fire",
                Address = "Haifa",
                SourceId = WebAgentHarness.WebSourceId,
                CreatedAt = DateTime.UtcNow
            }, new TestableMessageHandlerContext()));
        }

        [Fact]
        public async Task Geocode_handler_sends_coordinates()
        {
            var geocoder = Substitute.For<IAddressGeocoder>();
            geocoder.ToCoordinatesAsync("Eilat", Arg.Any<CancellationToken>())
                .Returns(new Coordinates { X = 34.95, Y = 29.55 });
            var handler = new GeocodeAddressHandler(geocoder, NullLogger<GeocodeAddressHandler>.Instance);
            var context = new TestableMessageHandlerContext();
            var eventId = Guid.NewGuid();

            await handler.Handle(new GeocodeAddressCommand { EventId = eventId, Address = "Eilat" }, context);

            var geocoded = context.SentMessages.Select(item => item.Message).OfType<AddressGeocodedCommand>().Single();
            Assert.Equal(eventId, geocoded.EventId);
            Assert.Equal(34.95, geocoded.X);
            Assert.Equal(29.55, geocoded.Y);
        }

        [Fact]
        public async Task AddressGeocoder_maps_nominatim_response()
        {
            var stub = new StubHttpMessageHandler { Content = """[{"lat":"32.0853","lon":"34.7818"}]""" };
            var factory = Substitute.For<IHttpClientFactory>();
            factory.CreateClient(Nominatim.HttpClientName).Returns(new HttpClient(stub)
            {
                BaseAddress = new Uri("https://nominatim.test/")
            });
            var geocoder = new AddressGeocoder(factory);

            var coordinates = await geocoder.ToCoordinatesAsync("Tel Aviv", CancellationToken.None);

            Assert.Equal(34.7818, coordinates.X);
            Assert.Equal(32.0853, coordinates.Y);
            Assert.Contains("search", stub.LastRequest!.RequestUri!.ToString());
        }

        [Fact]
        public async Task AddressGeocoder_requires_address()
        {
            var geocoder = new AddressGeocoder(Substitute.For<IHttpClientFactory>());
            await Assert.ThrowsAsync<ArgumentException>(() => geocoder.ToCoordinatesAsync(" ", CancellationToken.None));
        }

        private static Mail EnabledMail()
        {
            return new Mail
            {
                Host = "smtp.gmail.com",
                Port = 587,
                UserName = "notifier@test.com",
                Password = "secret"
            };
        }
    }
}
