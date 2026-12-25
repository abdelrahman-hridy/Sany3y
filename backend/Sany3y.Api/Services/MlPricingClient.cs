using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sany3y.Api.Services;

/// <summary>Exact POST /v1/predict body of the ML service (extra properties forbidden).</summary>
public sealed record MlPredictRequest(
    [property: JsonPropertyName("service_category")] string ServiceCategory,
    [property: JsonPropertyName("sub_category")] string SubCategory,
    [property: JsonPropertyName("zone_class")] string ZoneClass,
    [property: JsonPropertyName("distance_km")] double DistanceKm,
    [property: JsonPropertyName("is_peak_hour")] bool IsPeakHour,
    [property: JsonPropertyName("is_weekend")] bool IsWeekend);

/// <summary>Exact three fields returned by the ML service.</summary>
public sealed record MlPredictResponse(
    [property: JsonPropertyName("prediction_id")] int PredictionId,
    [property: JsonPropertyName("suggested_price")] decimal SuggestedPrice,
    [property: JsonPropertyName("model_version")] string ModelVersion);

/// <summary>Shape of GET /v1/health, used to check the ML service link.</summary>
public sealed record MlHealthResponse(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("model_ready")] bool ModelReady,
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("database")] string? Database);

public sealed class MlServiceException(string message, int? upstreamStatusCode = null)
    : Exception(message)
{
    public int? UpstreamStatusCode { get; } = upstreamStatusCode;
}

public interface IMlPricingClient
{
    Task<MlPredictResponse> PredictAsync(MlPredictRequest payload, CancellationToken cancellationToken = default);
    Task<MlHealthResponse> GetHealthAsync(CancellationToken cancellationToken = default);
}

public sealed class MlPricingClient(HttpClient http, ILogger<MlPricingClient> logger) : IMlPricingClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<MlPredictResponse> PredictAsync(MlPredictRequest payload, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("/v1/predict", payload, JsonOptions, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw await ToServiceExceptionAsync(response, "The ML pricing service rejected the request.", cancellationToken);

            return await response.Content.ReadFromJsonAsync<MlPredictResponse>(JsonOptions, cancellationToken)
                   ?? throw new MlServiceException("The ML pricing service returned an empty response.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Could not reach the ML pricing service at {BaseAddress}", http.BaseAddress);
            throw new MlServiceException("The ML pricing service is unavailable.");
        }
    }

    public async Task<MlHealthResponse> GetHealthAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await http.GetAsync("/v1/health", cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw await ToServiceExceptionAsync(response, "The ML pricing service health check failed.", cancellationToken);

            return await response.Content.ReadFromJsonAsync<MlHealthResponse>(JsonOptions, cancellationToken)
                   ?? throw new MlServiceException("The ML pricing service returned an empty health response.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Could not reach the ML pricing service at {BaseAddress}", http.BaseAddress);
            throw new MlServiceException("The ML pricing service is unavailable.");
        }
    }

    private static async Task<MlServiceException> ToServiceExceptionAsync(
        HttpResponseMessage response, string fallback, CancellationToken cancellationToken)
    {
        var statusCode = (int)response.StatusCode;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        string? detail = null;
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("detail", out var prop))
                detail = prop.ToString();
        }
        catch (JsonException)
        {
            // Non-JSON upstream error body; keep the generic message.
        }

        return new MlServiceException(
            string.IsNullOrWhiteSpace(detail) ? fallback : $"{fallback}: {detail}", statusCode);
    }
}
