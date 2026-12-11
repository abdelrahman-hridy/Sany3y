using NetTopologySuite.Geometries;
using Sany3y.Api.Models;

namespace Sany3y.Api.Models;

public class Request
{
    public Guid RequestId { get; set; }

    public Guid CustomerId { get; set; }

    public Categories CategoryId { get; set; }

    /// <summary>Must belong to CategoryId.</summary>
    public SubCategories SubCategoryId { get; set; }

    //public required string Description { get; set; }

    /// <summary>SRID 4326, exact point.</summary>
    public Point Location { get; set; } = default!;

    public float AvgDistance { get; set; }

    /// <summary>Coarse label shown in broadcasts.</summary>
    public AreaLabel AreaLabel { get; set; }

    //public DateTime? PreferredWindowStart { get; set; }
    //public DateTime? PreferredWindowEnd { get; set; }

    /// <summary>EGP, predicted price by AI model.</summary>
    public decimal BenchmarkPrice { get; set; }

    /// <summary>EGP, lower bound with a margin.</summary>
    public decimal PriceRangeMin { get; set; }

    /// <summary>EGP, upper bound (2x or 3x).</summary>
    public decimal PriceRangeMax { get; set; }

    /// <summary>Null when FALLBACK.</summary>
    public string? ModelVersion { get; set; }

    /// <summary>Null while DRAFT. Must be between PriceRangeMin and PriceRangeMax.</summary>
    public decimal? CustomerOfferPrice { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Draft;

    /// <summary>Null until accepted.</summary>
    public Guid? AcceptedBidId { get; set; }

    /// <summary>Null until accepted.</summary>
    public Guid? AssignedTechnicianId { get; set; }

    /// <summary>Null while DRAFT, set when published (OPEN).</summary>
    public DateTime? BiddingExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsPeakHour { get; set; }

    public bool IsWeekend { get; set; }

    public DateTime? AcceptedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    /// <summary>Optimistic concurrency token.</summary>
    //public byte[] RowVersion { get; set; } = default!;

    // Navigation
    public User Customer { get; set; } = default!;
    public ServiceCategory Category { get; set; } = default!;
    public SubCategory SubCategory { get; set; } = default!;
    public Technician? AssignedTechnician { get; set; }
    public Bid? AcceptedBid { get; set; }
    //public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    //public Review? Review { get; set; }
    //public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
