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

public sealed class MlServiceException(string message, int? upstreamStatusCode = null)
    : Exception(message)
{
    public int? UpstreamStatusCode { get; } = upstreamStatusCode;
}

public interface IMlPricingClient
{
    Task<MlPredictResponse> PredictAsync(MlPredictRequest payload, CancellationToken cancellationToken = default);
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
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("ML service returned {StatusCode}: {Body}", (int)response.StatusCode, body);
                throw new MlServiceException("The ML pricing service rejected the request.", (int)response.StatusCode);
            }

            return await response.Content.ReadFromJsonAsync<MlPredictResponse>(JsonOptions, cancellationToken)
                   ?? throw new MlServiceException("The ML pricing service returned an empty response.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            logger.LogError(ex, "Could not reach the ML pricing service at {BaseAddress}", http.BaseAddress);
            throw new MlServiceException("The ML pricing service is unavailable.");
        }
    }
}
