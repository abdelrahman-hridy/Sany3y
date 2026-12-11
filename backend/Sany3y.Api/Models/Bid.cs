using Sany3y.Api.Models;
namespace Sany3y.Api.Models;

public class Bid
{
    public Guid BidId { get; set; }

    /// <summary>Filtered unique with TechnicianId WHERE Status IN (Pending, Accepted).</summary>
    public Guid RequestId { get; set; }

    public Guid TechnicianId { get; set; }

    /// <summary>EGP, technician counter-price, must be &gt; 0.</summary>
    public decimal Price { get; set; }

    /// <summary>Must be &gt; 0.</summary>
    public short EtaMinutes { get; set; }

    public BidStatus Status { get; set; } = BidStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Set when a PENDING bid is edited in place.</summary>
    public DateTime? UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = default!;

    // Navigation
    public Request Request { get; set; } = default!;
    public Technician Technician { get; set; } = default!;
}
