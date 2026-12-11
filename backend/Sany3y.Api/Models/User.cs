using Sany3y.Api.Models;
namespace Sany3y.Api.Models;

public class User
{
    public Guid UserId { get; set; }

    public UserRole Role { get; set; }

    public required string FullName { get; set; }

    public required string PhoneNumber { get; set; }

    public string? Email { get; set; }

    /// <summary>Salted hash, never plaintext.</summary>
    public required string PasswordHash { get; set; }//password for now

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    //public Technician? Technician { get; set; }          // 1:1 when Role = Technician
    //public Wallet? Wallet { get; set; }                  // exactly one wallet
    public ICollection<Request> ServiceRequests { get; set; } = new List<Request>();
    public ICollection<Review> ReviewsWritten { get; set; } = new List<Review>();
}