using System.Net;
using System.Text;

namespace FieldEventManagementSystem.WebAgent.Tests
{
    internal sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public HttpStatusCode StatusCode { get; init; } = HttpStatusCode.OK;
        public string Content { get; init; } = "";
        public string MediaType { get; init; } = "application/json";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(StatusCode)
            {
                Content = new StringContent(Content, Encoding.UTF8, MediaType)
            });
        }
    }
}
