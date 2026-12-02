namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using HealthChecks.UI.Client;
    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Diagnostics.HealthChecks;

    internal sealed class InProcessHealthCheckHandler : DelegatingHandler
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public InProcessHealthCheckHandler(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var healthChecks = scope.ServiceProvider.GetRequiredService<HealthCheckService>();
            var report = await healthChecks.CheckHealthAsync(cancellationToken);

            var context = new DefaultHttpContext { Response = { Body = new MemoryStream() } };
            await UIResponseWriter.WriteHealthCheckUIResponse(context, report);
            var json = Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }
}
