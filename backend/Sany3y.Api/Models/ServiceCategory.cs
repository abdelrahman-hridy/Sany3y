using Sany3y.Api.Models;
namespace Sany3y.Api.Models;

public class ServiceCategory
{
    public Categories CategoryId { get; set; }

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
    public SubCategories SubCategoryId { get; set; }

    public Categories CategoryId { get; set; }

    public required string Name { get; set; }

    // Navigation
    public ServiceCategory Category { get; set; } = default!;
    public ICollection<Request> ServiceRequests { get; set; } = new List<Request>();
}