namespace Sany3y.Api.Models;

/// <summary>Config/lookup entity seeded from the ML service catalog.</summary>
public class ServiceCategory
{
    /// <summary>Matches ML service_category, e.g. "Plumbing".</summary>
    public required string Code { get; set; }

    public required string Name { get; set; }

    /// <summary>Config-only changes.</summary>
    public bool IsActive { get; set; } = true;

    // Navigation
    public ICollection<SubCategory> SubCategories { get; set; } = new List<SubCategory>();
    public ICollection<Technician> Technicians { get; set; } = new List<Technician>();
    public ICollection<Request> ServiceRequests { get; set; } = new List<Request>();
}

public class SubCategory
{
    /// <summary>Matches ML sub_category, e.g. "Fix_Faucet".</summary>
    public required string Code { get; set; }

    public required string CategoryCode { get; set; }

    public required string Name { get; set; }

    // Navigation
    public ServiceCategory Category { get; set; } = default!;
    public ICollection<Request> ServiceRequests { get; set; } = new List<Request>();
}
