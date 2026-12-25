using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Sany3y.Api.Data;
using Sany3y.Api.dtos;
using Sany3y.Api.Models;
using Sany3y.Api.Services;
using static Sany3y.Api.Endpoints.EndpointHelpers;

namespace Sany3y.Api.Endpoints;

public static class RequestEndpoints
{
    public static void MapRequestEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/requests").RequireAuthorization().WithTags("Requests");

        // Step (a): get a benchmark price from the ML service and persist a Draft request
        // with ModelVersion and PredictionId for assessment.
        group.MapPost("/quote", async (
            QuoteRequest dto,
            ClaimsPrincipal claims,
            Sany3yDbContext db,
            IMlPricingClient ml,
            CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var errors = ValidateQuote(dto);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            MlPredictResponse prediction;
            try
            {
                prediction = await ml.PredictAsync(new MlPredictRequest(
                    dto.CategoryCode,
                    dto.SubCategoryCode,
                    dto.ZoneClass,
                    dto.DistanceKm,
                    dto.IsPeakHour,
                    dto.IsWeekend), ct);
            }
            catch (MlServiceException ex)
            {
                return ex.UpstreamStatusCode switch
                {
                    422 => Results.UnprocessableEntity(new { error = ex.Message }),
                    503 or null => Results.Json(new { error = ex.Message },
                        statusCode: StatusCodes.Status503ServiceUnavailable),
                    _ => Results.Json(new { error = ex.Message },
                        statusCode: StatusCodes.Status502BadGateway)
                };
            }

            if (prediction.SuggestedPrice <= 0)
                return Results.Json(new { error = "The ML pricing service returned an invalid price." },
                    statusCode: StatusCodes.Status502BadGateway);

            var (min, max) = ServiceCatalog.PriceBounds(prediction.SuggestedPrice);
            var request = new Request
            {
                RequestId = Guid.NewGuid(),
                CustomerId = userId.Value,
                CategoryCode = dto.CategoryCode,
                SubCategoryCode = dto.SubCategoryCode,
                ZoneClass = dto.ZoneClass,
                Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                DistanceKm = dto.DistanceKm,
                IsPeakHour = dto.IsPeakHour,
                IsWeekend = dto.IsWeekend,
                BenchmarkPrice = prediction.SuggestedPrice,
                PriceRangeMin = min,
                PriceRangeMax = max,
                PredictionId = prediction.PredictionId,
                ModelVersion = prediction.ModelVersion,
                Status = RequestStatus.Draft
            };

            db.Requests.Add(request);
            await db.SaveChangesAsync(ct);

            return Results.Created($"/requests/{request.RequestId}", new QuoteResponse(
                request.RequestId,
                request.PredictionId,
                request.BenchmarkPrice,
                request.PriceRangeMin,
                request.PriceRangeMax,
                request.ModelVersion));
        })
            .WithName("QuoteRequest")
            .WithSummary("Step (a): get an ML benchmark price and save a Draft request")
            .Produces<QuoteResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .RequireAuthorization(p => p.RequireRole("Customer"));

        // Step (b): client confirms the benchmark price and publishes the request for bidding.
        group.MapPost("/{requestId:guid}/confirm", async (
            Guid requestId,
            ConfirmRequest dto,
            ClaimsPrincipal claims,
            Sany3yDbContext db,
            CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var request = await db.Requests.AsNoTracking()
                .FirstOrDefaultAsync(r => r.RequestId == requestId && r.CustomerId == userId.Value, ct);
            if (request is null)
                return Results.NotFound();

            if (request.Status != RequestStatus.Draft)
                return Results.Conflict(new { error = "Only draft requests can be confirmed." });

            if (dto.CustomerOfferPrice != request.BenchmarkPrice)
                return Results.ValidationProblem(Error("customerOfferPrice",
                    "For v1 the customer offer price must equal the benchmark price."));

            if (dto.CustomerOfferPrice < request.PriceRangeMin || dto.CustomerOfferPrice > request.PriceRangeMax)
                return Results.ValidationProblem(Error("customerOfferPrice", "Offer price is outside the allowed range."));

            var updated = await db.Requests
                .Where(r => r.RequestId == requestId && r.CustomerId == userId.Value && r.Status == RequestStatus.Draft)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.CustomerOfferPrice, dto.CustomerOfferPrice)
                    .SetProperty(r => r.Status, RequestStatus.Open), ct);

            if (updated == 0)
                return Results.Conflict(new { error = "Request is no longer a draft." });

            var confirmed = await db.Requests.AsNoTracking().FirstAsync(r => r.RequestId == requestId, ct);
            return Results.Ok(ToResponse(confirmed));
        })
            .WithName("ConfirmRequest")
            .WithSummary("Step (b): confirm the benchmark price and publish the request for bidding")
            .Produces<RequestResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(p => p.RequireRole("Customer"));

        // Customer's own requests (including drafts, so ModelVersion/benchmark are reviewable).
        group.MapGet("/my", async (ClaimsPrincipal claims, Sany3yDbContext db, CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var requests = await db.Requests.AsNoTracking()
                .Where(r => r.CustomerId == userId.Value)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct);

            return Results.Ok(requests.Select(r => ToResponse(r)).ToArray());
        })
            .WithName("GetMyRequests")
            .WithSummary("List the customer's own requests, including drafts")
            .Produces<RequestResponse[]>(StatusCodes.Status200OK)
            .RequireAuthorization(p => p.RequireRole("Customer"));

        // Technician sees Open requests matching their service category.
        // Exact coordinates are hidden until the technician is assigned.
        group.MapGet("/available", async (ClaimsPrincipal claims, Sany3yDbContext db, CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var tech = await db.Technicians.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TechnicianId == userId.Value, ct);
            if (tech is null)
                return Results.Forbid();

            var requests = await db.Requests.AsNoTracking()
                .Where(r => r.Status == RequestStatus.Open && r.CategoryCode == tech.CategoryCode)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct);

            return Results.Ok(requests.Select(r => ToResponse(r, includeExactLocation: false)).ToArray());
        })
            .WithName("GetAvailableRequests")
            .WithSummary("List Open requests in the technician's service category (exact coordinates hidden)")
            .Produces<RequestResponse[]>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .RequireAuthorization(p => p.RequireRole("Technician"));

        group.MapGet("/{requestId:guid}", async (
            Guid requestId,
            ClaimsPrincipal claims,
            Sany3yDbContext db,
            CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var request = await db.Requests.AsNoTracking()
                .FirstOrDefaultAsync(r => r.RequestId == requestId, ct);
            if (request is null)
                return Results.NotFound();

            var role = GetRole(claims);
            if (role == "Customer" && request.CustomerId != userId.Value)
                return Results.Forbid();
            if (role == "Technician" && request.AssignedTechnicianId != userId.Value)
            {
                var tech = await db.Technicians.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.TechnicianId == userId.Value, ct);
                if (tech is null || request.Status != RequestStatus.Open || request.CategoryCode != tech.CategoryCode)
                    return Results.Forbid();
            }

            var includeLocation = request.CustomerId == userId.Value || request.AssignedTechnicianId == userId.Value;
            return Results.Ok(ToResponse(request, includeLocation));
        })
            .WithName("GetRequest")
            .WithSummary("Get one request by ID; exact coordinates are hidden from unassigned technicians")
            .Produces<RequestResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        // Step 3(c): customer sees all bids made for their request.
        group.MapGet("/{requestId:guid}/bids", async (
            Guid requestId,
            ClaimsPrincipal claims,
            Sany3yDbContext db,
            CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var ownsRequest = await db.Requests.AsNoTracking()
                .AnyAsync(r => r.RequestId == requestId && r.CustomerId == userId.Value, ct);
            if (!ownsRequest)
                return Results.NotFound();

            var bids = await db.Bids.AsNoTracking()
                .Where(b => b.RequestId == requestId)
                .Include(b => b.Technician).ThenInclude(t => t.User)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync(ct);

            return Results.Ok(bids.Select(ToResponse).ToArray());
        })
            .WithName("GetRequestBids")
            .WithSummary("Step 3(c): list all bids on the customer's request")
            .Produces<BidResponse[]>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization(p => p.RequireRole("Customer"));
    }

    private static Dictionary<string, string[]> ValidateQuote(QuoteRequest dto)
    {
        var errors = new Dictionary<string, string[]>();

        if (!ServiceCatalog.IsValidSubCategory(dto.CategoryCode, dto.SubCategoryCode))
            errors["categoryCode"] = ["CategoryCode and SubCategoryCode must be a valid pair from the catalog."];

        if (!ServiceCatalog.IsValidZone(dto.ZoneClass))
            errors["zoneClass"] = [$"ZoneClass must be one of: {string.Join(", ", ServiceCatalog.ZoneClasses)}."];

        if (dto.DistanceKm is < 0 or > 50)
            errors["distanceKm"] = ["DistanceKm must be between 0 and 50."];

        if (!IsValidCoordinates(dto.Latitude, dto.Longitude))
            errors["location"] = ["Provide valid latitude (-90..90) and longitude (-180..180)."];

        if (dto.Description?.Length > 1000)
            errors["description"] = ["Description must be at most 1000 characters."];

        return errors;
    }
}
