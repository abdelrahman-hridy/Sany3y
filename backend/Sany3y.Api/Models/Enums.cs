namespace Sany3y.Api.Models;

public enum UserRole
{
    Customer,
    Technician,
    System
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
}

public enum TransactionType
{
    TopUp,
    EscrowHold,
    EscrowRelease,
    Commission,
    Refund
}

public enum AreaLabel
{
    Zone_A,
    Zone_B,
    Zone_C
}


public enum Categories
{
    Plumber,
    Electrician,
    Carpenter
}

public enum SubCategories
{

}
