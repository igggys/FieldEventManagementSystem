namespace FieldEventManagementSystem.BackendApplication.ApplicationModel
{
    using System.Reflection;
    using FieldEventManagementSystem.Options;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.OpenApi;
    using Swashbuckle.AspNetCore.SwaggerGen;

    internal sealed class SwaggerAuthorizationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var metadata = context.MethodInfo.GetCustomAttributes(true)
                .Concat(context.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? [])
                .ToArray();

            if (metadata.OfType<AllowAnonymousAttribute>().Any())
                return;

            var authorize = metadata.OfType<AuthorizeAttribute>().ToArray();
            if (authorize.Length == 0)
                return;

            operation.Security ??= [];
            if (authorize.Any(item => item.AuthenticationSchemes == WebAgent.AuthenticationScheme))
            {
                operation.Security.Add(Requirement("ApiKey"));
                return;
            }

            operation.Security.Add(Requirement("Bearer"));
        }

        private static OpenApiSecurityRequirement Requirement(string schemeId)
        {
            return new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(schemeId)] = []
            };
        }
    }
}
