namespace Sany3y.Api.Models;

public class User
{
    public Guid UserId { get; set; }

    public UserRole Role { get; set; }

    public required string FullName { get; set; }

    /// <summary>Unique. Normalized (trimmed) at signup.</summary>
    public required string PhoneNumber { get; set; }

    /// <summary>Unique when not null. Normalized (trimmed, lowercased) at signup.</summary>
    public string? Email { get; set; }

    /// <summary>Salted hash produced by IPasswordHasher&lt;User&gt;, never plaintext.</summary>
    public string PasswordHash { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Technician? Technician { get; set; }
    public ICollection<Request> ServiceRequests { get; set; } = new List<Request>();
    public ICollection<Review> ReviewsWritten { get; set; } = new List<Review>();
}
