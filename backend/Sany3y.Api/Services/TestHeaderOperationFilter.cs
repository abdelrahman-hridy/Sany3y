using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Sany3y.Api.Services;

/// <summary>
/// When token auth is disabled, documents the X-Test-Role / X-Test-User-Id headers on protected
/// endpoints so Swagger UI can switch identities without clicking Authorize.
/// </summary>
public sealed class TestHeaderOperationFilter(IConfiguration configuration) : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (configuration.GetValue("Auth:RequireToken", true))
            return;

        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var requiresAuth = metadata.OfType<IAuthorizeData>().Any()
                           || metadata.OfType<AuthorizationPolicy>().Any();
        if (!requiresAuth)
            return;

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = TestAuthenticationHandler.RoleHeader,
            In = ParameterLocation.Header,
            Required = false,
            Description = "Test identity: Customer (default), Technician, or Technician2. Token auth is disabled.",
            Schema = new OpenApiSchema
            {
                Type = JsonSchemaType.String,
                Enum = ["Customer", "Technician", "Technician2"],
                Default = "Customer"
            }
        });
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = TestAuthenticationHandler.UserIdHeader,
            In = ParameterLocation.Header,
            Required = false,
            Description = "Optional: GUID of any existing user to act as (overrides X-Test-Role).",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }
}
