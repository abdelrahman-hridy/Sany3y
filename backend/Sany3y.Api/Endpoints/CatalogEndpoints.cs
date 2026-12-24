using Sany3y.Api.Data;
using Sany3y.Api.dtos;

namespace Sany3y.Api.Endpoints;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this WebApplication app)
    {
        app.MapGet("/catalog", () => Results.Ok(new CatalogResponse(
            ServiceCatalog.Categories
                .Select(c => new CategoryWithSubCategories(c.Key, ServiceCatalog.Humanize(c.Key), c.Value))
                .ToArray(),
            ServiceCatalog.ZoneClasses,
            ServiceCatalog.MinPriceMultiplier,
            ServiceCatalog.MaxPriceMultiplier)));
    }
}
