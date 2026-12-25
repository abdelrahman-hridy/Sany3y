namespace Sany3y.Api.Models;

public class Request
{
    public Guid RequestId { get; set; }

    public Guid CustomerId { get; set; }

    public required string CategoryCode { get; set; }

    /// <summary>Must belong to CategoryCode.</summary>
    public required string SubCategoryCode { get; set; }

    /// <summary>District pricing tier: Class_A, Class_B or Class_C (ML zone_class).</summary>
    public required string ZoneClass { get; set; }

    public string? Description { get; set; }

    /// <summary>WGS84 latitude (-90..90). Exposed only to the owner / assigned technician in v1.</summary>
    public double Latitude { get; set; }

    /// <summary>WGS84 longitude (-180..180). Exposed only to the owner / assigned technician in v1.</summary>
    public double Longitude { get; set; }

    /// <summary>Technician-to-customer distance in km supplied for ML pricing (0..50).</summary>
    public float DistanceKm { get; set; }

    public bool IsPeakHour { get; set; }

    public bool IsWeekend { get; set; }

    /// <summary>EGP, predicted benchmark price returned by the ML service.</summary>
    public decimal BenchmarkPrice { get; set; }

    /// <summary>EGP, benchmark * 0.8.</summary>
    public decimal PriceRangeMin { get; set; }

    /// <summary>EGP, benchmark * 3.</summary>
    public decimal PriceRangeMax { get; set; }

    /// <summary>ML prediction_id, kept for assessment / feedback loop.</summary>
    public int PredictionId { get; set; }

    /// <summary>ML model_version that produced BenchmarkPrice, kept for assessment.</summary>
    public string? ModelVersion { get; set; }

    /// <summary>Null while Draft. Must be within [PriceRangeMin, PriceRangeMax] when confirmed.</summary>
    public decimal? CustomerOfferPrice { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Draft;

    /// <summary>Null until accepted.</summary>
    public Guid? AcceptedBidId { get; set; }

    /// <summary>Null until accepted.</summary>
    public Guid? AssignedTechnicianId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? AcceptedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    // Navigation
    public User Customer { get; set; } = default!;
    public ServiceCategory Category { get; set; } = default!;
    public SubCategory SubCategory { get; set; } = default!;
    public Technician? AssignedTechnician { get; set; }
    public Bid? AcceptedBid { get; set; }
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public Review? Review { get; set; }
}
