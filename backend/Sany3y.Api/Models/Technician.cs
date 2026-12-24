namespace Sany3y.Api.Models;

public class Technician
{
    /// <summary>PK and FK to Users.UserId (1:1).</summary>
    public Guid TechnicianId { get; set; }

    /// <summary>Code from ServiceCategories; all Open requests in this category are visible.
    /// The category defines the available subcategories; technicians do not pick them.</summary>
    public required string CategoryCode { get; set; }

    public int? YearsExperience { get; set; }

    /// <summary>Last known WGS84 latitude. Live location streaming is planned for v2.</summary>
    public double? LastKnownLatitude { get; set; }

    /// <summary>Last known WGS84 longitude. Live location streaming is planned for v2.</summary>
    public double? LastKnownLongitude { get; set; }

    public DateTime? LocationUpdatedAt { get; set; }

    public bool IsOnline { get; set; }

    /// <summary>Null = free. Unique partial index WHERE NOT NULL (one active job per technician).</summary>
    public Guid? ActiveRequestId { get; set; }

    /// <summary>0.00 to 5.00, aggregate of reviews.</summary>
    public decimal AverageRating { get; set; }

    public int RatingCount { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;

    // Navigation
    public User User { get; set; } = default!;
    public ServiceCategory Category { get; set; } = default!;
    public Request? ActiveRequest { get; set; }
    public ICollection<Request> AssignedRequests { get; set; } = new List<Request>();
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}
