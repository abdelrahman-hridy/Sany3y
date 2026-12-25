using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Sany3y.Api.Services;

/// <summary>
/// Minimal API's .RequireAuthorization() stores AuthorizationPolicy/IAuthorizeData in endpoint
/// metadata, which Swashbuckle does not translate into OpenAPI security requirements automatically.
/// This filter makes the "Authorize" button actually send the Bearer token on protected routes.
/// </summary>
public sealed class BearerSecurityOperationFilter(IConfiguration configuration) : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (!configuration.GetValue("Auth:RequireToken", true))
            return;

        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var requiresAuth = metadata.OfType<IAuthorizeData>().Any()
                           || metadata.OfType<AuthorizationPolicy>().Any();
        if (!requiresAuth)
            return;

        var schemeReference = new OpenApiSecuritySchemeReference("Bearer", context.Document);
        operation.Security ??= [];
        if (operation.Security.Any(s => s.ContainsKey(schemeReference)))
            return;

        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [schemeReference] = []
        });
    }
}
