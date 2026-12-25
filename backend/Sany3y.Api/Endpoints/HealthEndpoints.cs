using Sany3y.Api.Services;

namespace Sany3y.Api.Endpoints;

public static class HealthEndpoints
{
    public static void MapHealthEndpoints(this WebApplication app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
            .WithName("GetHealth")
            .WithTags("Health")
            .WithSummary("API liveness check")
            .Produces(StatusCodes.Status200OK);

        // Verifies the configured ML service link (MlService:BaseUrl) and loaded model.
        app.MapGet("/health/ml", async (IMlPricingClient ml, CancellationToken ct) =>
        {
            try
            {
                var health = await ml.GetHealthAsync(ct);
                return health.ModelReady && health.Status == "ok"
                    ? Results.Ok(health)
                    : Results.Json(health, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
            catch (MlServiceException ex)
            {
                return Results.Json(new { error = ex.Message },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        })
            .WithName("GetMlHealth")
            .WithTags("Health")
            .WithSummary("Check the configured ML pricing service link and loaded model")
            .Produces<MlHealthResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status503ServiceUnavailable);
    }
}
