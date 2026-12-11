using System.Transactions;
namespace Sany3y.Api.Models;

public class Wallet
{
    public Guid WalletId { get; set; }

    /// <summary>Unique: one wallet per user.</summary>
    public Guid UserId { get; set; }

    /// <summary>CHECK &gt;= 0.</summary>
    public decimal AvailableBalance { get; set; }

    /// <summary>Virtual escrow, CHECK &gt;= 0.</summary>
    public decimal HeldBalance { get; set; }

    public string Currency { get; set; } = "EGP";

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public byte[] RowVersion { get; set; } = default!;

    // Navigation
    public User User { get; set; } = default!;
    /// <summary>Ledger entries (append-only).</summary>
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
