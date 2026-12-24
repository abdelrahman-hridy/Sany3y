namespace Sany3y.Api.dtos;

/// <summary>
/// Step (a) of request creation: everything the ML service needs, without any price.
/// Coordinates are WGS84 (SRID 4326); DistanceKm is the technician-to-customer distance in km.
/// </summary>
public record QuoteRequest(
    string CategoryCode,
    string SubCategoryCode,
    string ZoneClass,
    float DistanceKm,
    bool IsPeakHour,
    bool IsWeekend,
    double Latitude,
    double Longitude,
    string? Description);

/// <summary>
/// Step (a) result. The quote is persisted as a Draft Request with ModelVersion and PredictionId
/// so the benchmark and its provenance are stored before the client confirms.
/// </summary>
public record QuoteResponse(
    Guid RequestId,
    int PredictionId,
    decimal BenchmarkPrice,
    decimal PriceRangeMin,
    decimal PriceRangeMax,
    string? ModelVersion);

/// <summary>Step (b): for v1 the client sends the benchmark price exactly as returned.</summary>
public record ConfirmRequest(decimal CustomerOfferPrice);

public record RequestResponse(
    Guid RequestId,
    Guid CustomerId,
    string CategoryCode,
    string SubCategoryCode,
    string ZoneClass,
    string? Description,
    double? Latitude,
    double? Longitude,
    float DistanceKm,
    bool IsPeakHour,
    bool IsWeekend,
    decimal BenchmarkPrice,
    decimal PriceRangeMin,
    decimal PriceRangeMax,
    int PredictionId,
    string? ModelVersion,
    decimal? CustomerOfferPrice,
    string Status,
    Guid? AcceptedBidId,
    Guid? AssignedTechnicianId,
    DateTime CreatedAt,
    DateTime? AcceptedAt,
    DateTime? EndedAt);

public record PlaceBidRequest(decimal Price, short EtaMinutes);

public record BidResponse(
    Guid BidId,
    Guid RequestId,
    Guid TechnicianId,
    string TechnicianName,
    decimal TechnicianAverageRating,
    int TechnicianRatingCount,
    decimal Price,
    short EtaMinutes,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public record AcceptBidRequest(Guid BidId);

public record CreateReviewRequest(byte Rating, string? ReviewText);

public record ReviewResponse(
    Guid ReviewId,
    Guid RequestId,
    Guid CustomerId,
    Guid TechnicianId,
    byte Rating,
    string? ReviewText,
    DateTime CreatedAt);

public record CategoryWithSubCategories(string Code, string Name, string[] SubCategories);

public record CatalogResponse(
    CategoryWithSubCategories[] Categories,
    string[] ZoneClasses,
    decimal MinPriceMultiplier,
    decimal MaxPriceMultiplier);
