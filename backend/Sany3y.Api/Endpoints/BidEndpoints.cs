using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Sany3y.Api.Data;
using Sany3y.Api.dtos;
using Sany3y.Api.Models;
using static Sany3y.Api.Endpoints.EndpointHelpers;

namespace Sany3y.Api.Endpoints;

public static class BidEndpoints
{
    public static void MapBidEndpoints(this WebApplication app)
    {
        var requests = app.MapGroup("/requests").RequireAuthorization().WithTags("Bids");
        var bids = app.MapGroup("/bids").RequireAuthorization().WithTags("Bids");

        // technician places a bid on an Open request in their category.
        requests.MapPost("/{requestId:guid}/bids", async (
            Guid requestId,
            PlaceBidRequest dto,
            ClaimsPrincipal claims,
            Sany3yDbContext db,
            CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var tech = await db.Technicians.AsNoTracking()
                .FirstOrDefaultAsync(t => t.TechnicianId == userId.Value, ct);
            if (tech is null)
                return Results.Forbid();

            var request = await db.Requests.FirstOrDefaultAsync(r => r.RequestId == requestId, ct);
            if (request is null)
                return Results.NotFound();

            if (request.Status != RequestStatus.Open)
                return Results.Conflict(new { error = "Bids are only allowed on open requests." });

            if (request.CategoryCode != tech.CategoryCode)
                return Results.Forbid();

            if (tech.ActiveRequestId is not null || request.AssignedTechnicianId is not null)
                return Results.Conflict(new { error = "The technician or the request is already booked." });

            var priceError = ValidateBidPrice(dto.Price, request);
            if (priceError is not null)
                return Results.ValidationProblem(priceError);

            if (dto.EtaMinutes <= 0)
                return Results.ValidationProblem(Error("etaMinutes", "ETA must be greater than zero."));

            var alreadyBid = await db.Bids.AnyAsync(b =>
                b.RequestId == requestId && b.TechnicianId == userId.Value &&
                (b.Status == BidStatus.Pending || b.Status == BidStatus.Accepted), ct);
            if (alreadyBid)
                return Results.Conflict(new { error = "You already have an active bid on this request; update it instead." });

            var bid = new Bid
            {
                BidId = Guid.NewGuid(),
                RequestId = requestId,
                TechnicianId = userId.Value,
                Price = dto.Price,
                EtaMinutes = dto.EtaMinutes,
                Status = BidStatus.Pending,
                CreatedAt = DateTime.UtcNow
            };
            db.Bids.Add(bid);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(new { error = "You already have an active bid on this request." });
            }

            var created = await db.Bids.AsNoTracking()
                .Include(b => b.Technician).ThenInclude(t => t.User)
                .FirstAsync(b => b.BidId == bid.BidId, ct);
            return Results.Created($"/bids/{bid.BidId}", ToResponse(created));
        })
            .WithName("PlaceBid")
            .WithSummary("Technician places a bid within the request's price range")
            .Produces<BidResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(p => p.RequireRole("Technician"));

        // Technician can edit their own pending bid before acceptance.
        bids.MapPut("/{bidId:guid}", async (
            Guid bidId,
            PlaceBidRequest dto,
            ClaimsPrincipal claims,
            Sany3yDbContext db,
            CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var bid = await db.Bids.Include(b => b.Request)
                .FirstOrDefaultAsync(b => b.BidId == bidId, ct);
            if (bid is null)
                return Results.NotFound();

            if (bid.TechnicianId != userId.Value)
                return Results.Forbid();

            if (bid.Status != BidStatus.Pending || bid.Request.Status != RequestStatus.Open)
                return Results.Conflict(new { error = "Only pending bids on open requests can be edited." });

            var priceError = ValidateBidPrice(dto.Price, bid.Request);
            if (priceError is not null)
                return Results.ValidationProblem(priceError);

            if (dto.EtaMinutes <= 0)
                return Results.ValidationProblem(Error("etaMinutes", "ETA must be greater than zero."));

            bid.Price = dto.Price;
            bid.EtaMinutes = dto.EtaMinutes;
            bid.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(ct);

            var updated = await db.Bids.AsNoTracking()
                .Include(b => b.Technician).ThenInclude(t => t.User)
                .FirstAsync(b => b.BidId == bidId, ct);
            return Results.Ok(ToResponse(updated));
        })
            .WithName("UpdateBid")
            .WithSummary("Technician edits their own pending bid on an open request")
            .Produces<BidResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(p => p.RequireRole("Technician"));

        // Step 3(d): client accepts exactly one bid. Atomic transitions prevent double booking
        // and concurrent acceptances.
        requests.MapPost("/{requestId:guid}/accept", async (
            Guid requestId,
            AcceptBidRequest dto,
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

            if (request.Status != RequestStatus.Open)
                return Results.Conflict(new { error = "Only open requests can have a bid accepted." });

            var bid = await db.Bids.AsNoTracking()
                .FirstOrDefaultAsync(b => b.BidId == dto.BidId && b.RequestId == requestId, ct);
            if (bid is null || bid.Status != BidStatus.Pending)
                return Results.NotFound();

            var priceError = ValidateBidPrice(bid.Price, request);
            if (priceError is not null)
                return Results.Conflict(new { error = "The bid price is outside the request's allowed range." });

            var now = DateTime.UtcNow;
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var accepted = await db.Requests
                .Where(r => r.RequestId == requestId && r.CustomerId == userId.Value && r.Status == RequestStatus.Open)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, RequestStatus.Accepted)
                    .SetProperty(r => r.AcceptedBidId, dto.BidId)
                    .SetProperty(r => r.AssignedTechnicianId, bid.TechnicianId)
                    .SetProperty(r => r.AcceptedAt, now), ct);
            if (accepted == 0)
                return Results.Conflict(new { error = "Request is no longer open." });

            var technicianLocked = await db.Technicians
                .Where(t => t.TechnicianId == bid.TechnicianId && t.ActiveRequestId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.ActiveRequestId, (Guid?)requestId), ct);
            if (technicianLocked == 0)
                return Results.Conflict(new { error = "Technician is already assigned to another job." });

            await db.Bids
                .Where(b => b.BidId == dto.BidId && b.Status == BidStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BidStatus.Accepted), ct);

            await db.Bids
                .Where(b => b.RequestId == requestId && b.BidId != dto.BidId && b.Status == BidStatus.Pending)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BidStatus.Rejected), ct);

            await tx.CommitAsync(ct);

            var result = await db.Requests.AsNoTracking().FirstAsync(r => r.RequestId == requestId, ct);
            return Results.Ok(ToResponse(result));
        })
            .WithName("AcceptBid")
            .WithSummary("Step 3(d): customer accepts exactly one bid")
            .Produces<RequestResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(p => p.RequireRole("Customer"));

        // the job is done once the client marks it completed;
        // this is the only state that allows a review.
        requests.MapPost("/{requestId:guid}/complete", async (
            Guid requestId,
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

            if (request.Status != RequestStatus.Accepted)
                return Results.Conflict(new { error = "Only accepted requests can be completed." });

            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var updated = await db.Requests
                .Where(r => r.RequestId == requestId && r.CustomerId == userId.Value && r.Status == RequestStatus.Accepted)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(r => r.Status, RequestStatus.Completed)
                    .SetProperty(r => r.EndedAt, DateTime.UtcNow), ct);
            if (updated == 0)
                return Results.Conflict(new { error = "Request is no longer accepted." });

            if (request.AssignedTechnicianId is not null)
            {
                await db.Technicians
                    .Where(t => t.TechnicianId == request.AssignedTechnicianId && t.ActiveRequestId == requestId)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.ActiveRequestId, (Guid?)null), ct);
            }

            await tx.CommitAsync(ct);

            var result = await db.Requests.AsNoTracking().FirstAsync(r => r.RequestId == requestId, ct);
            return Results.Ok(ToResponse(result));
        })
            .WithName("CompleteRequest")
            .WithSummary("Mark an accepted request as Completed (required before reviewing)")
            .Produces<RequestResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(p => p.RequireRole("Customer"));
    }

    private static Dictionary<string, string[]>? ValidateBidPrice(decimal price, Request request)
    {
        if (price <= 0 || price < request.PriceRangeMin || price > request.PriceRangeMax)
            return Error("price",
                $"Bid price must be between {request.PriceRangeMin:0.00} and {request.PriceRangeMax:0.00} EGP.");
        return null;
    }
}
