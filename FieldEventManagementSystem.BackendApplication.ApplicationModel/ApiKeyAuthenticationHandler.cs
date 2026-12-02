namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Security.Claims;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Encodings.Web;
    using FieldEventManagementSystem.Options;
    using Microsoft.AspNetCore.Authentication;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;

    public sealed class ApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IOptions<WebAgent> webAgent) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(Backend.ApiKeyHeaderName, out var provided)
                || string.IsNullOrWhiteSpace(provided))
                return Task.FromResult(AuthenticateResult.NoResult());

            var expected = webAgent.Value.ApiKey;
            if (string.IsNullOrEmpty(expected) || !FixedEquals(provided.ToString(), expected))
                return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));

            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.Name, "WebAgent"),
                    new Claim(ClaimTypes.Role, "WebAgent")
                ],
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }

        private static bool FixedEquals(string left, string right)
        {
            var leftBytes = Encoding.UTF8.GetBytes(left);
            var rightBytes = Encoding.UTF8.GetBytes(right);
            if (leftBytes.Length != rightBytes.Length)
                return false;

            return CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
        }
    }
}
