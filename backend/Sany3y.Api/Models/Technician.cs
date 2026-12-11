using NetTopologySuite.Geometries;
using Sany3y.Api.Models;

namespace Sany3y.Api.Models;

public class Technician
{
    /// <summary>PK and FK to Users.UserId (1:1).</summary>
    public Guid TechnicianId { get; set; }

    /// <summary>SRID 4326, spatial index. Live position is kept in Redis.</summary>
    public Point? LastKnownLocation { get; set; }

    public DateTime? LocationUpdatedAt { get; set; }

    public bool IsOnline { get; set; }

    /// <summary>Null = free. Filtered unique index WHERE NOT NULL.</summary>
    public Guid? ActiveRequestId { get; set; }

    public int CategoryId { get; set; }

    /// <summary>0.00 to 5.00, aggregate of reviews.</summary>
    public decimal AverageRating { get; set; }

    public int RatingCount { get; set; }

    public VerificationStatus VerificationStatus { get; set; } = VerificationStatus.Pending;

    public byte[] RowVersion { get; set; } = default!;

    // Navigation
    public User User { get; set; } = default!;
    public ServiceCategory Category { get; set; } = default!;
    public Request? ActiveRequest { get; set; }
    public ICollection<Request> AssignedRequests { get; set; } = new List<Request>();
    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}