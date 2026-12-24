namespace Sany3y.Api.Models;

public enum UserRole
{
    Customer,
    Technician
}

public enum VerificationStatus
{
    Pending,
    Verified,
    Rejected
}

public enum RequestStatus
{
    Draft,
    Open,
    Accepted,
    EnRoute,
    InProgress,
    Completed,
    Cancelled,
    Expired
}

public enum BidStatus
{
    Pending,
    Accepted,
    Rejected
}

public enum TransactionType
{
    TopUp,
    EscrowHold,
    EscrowRelease,
    Commission,
    Refund
}
