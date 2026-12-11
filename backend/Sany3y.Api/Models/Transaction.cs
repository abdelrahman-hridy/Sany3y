using Sany3y.Api.Models;
namespace Sany3y.Api.Models;

/// <summary>Append-only ledger entry.</summary>
public class Transaction
{
    /// <summary>IDENTITY, strictly increasing.</summary>
    public long TransactionId { get; set; }

    public Guid WalletId { get; set; }

    /// <summary>Null for top-ups.</summary>
    public Guid? RequestId { get; set; }

    public TransactionType Type { get; set; }

    /// <summary>Signed change to AvailableBalance.</summary>
    public decimal AvailableDelta { get; set; }

    /// <summary>Signed change to HeldBalance.</summary>
    public decimal HeldDelta { get; set; }

    /// <summary>Snapshot for audit.</summary>
    public decimal AvailableBalanceAfter { get; set; }

    /// <summary>Snapshot for audit.</summary>
    public decimal HeldBalanceAfter { get; set; }

    /// <summary>Unique: duplicate retries cannot double-post.</summary>
    public Guid IdempotencyKey { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public Wallet Wallet { get; set; } = default!;
    public ServiceRequest? Request { get; set; }
}
