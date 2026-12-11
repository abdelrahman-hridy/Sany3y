namespace Sany3y.Api.Models;

public class Review
{
    public Guid ReviewId { get; set; }

    /// <summary>Unique: one review per request, allowed only when Status = Completed.</summary>
    public Guid RequestId { get; set; }

    /// <summary>Must match the request's customer.</summary>
    public Guid CustomerId { get; set; }

    /// <summary>Must match the request's AssignedTechnicianId.</summary>
    public Guid TechnicianId { get; set; }

    /// <summary>1 to 5.</summary>
    public byte Rating { get; set; }

    public string? ReviewText { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Request Request { get; set; } = default!;
    public User Customer { get; set; } = default!;
    public Technician Technician { get; set; } = default!;
}
