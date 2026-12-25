using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Sany3y.Api.Data;
using Sany3y.Api.dtos;
using Sany3y.Api.Models;
using static Sany3y.Api.Endpoints.EndpointHelpers;

namespace Sany3y.Api.Endpoints;

public static class ReviewEndpoints
{
    public static void MapReviewEndpoints(this WebApplication app)
    {
        // Step 5: one review per completed request, written by the customer about the assigned technician.
        app.MapPost("/requests/{requestId:guid}/reviews", async (
            Guid requestId,
            CreateReviewRequest dto,
            ClaimsPrincipal claims,
            Sany3yDbContext db,
            CancellationToken ct) =>
        {
            var userId = GetUserId(claims);
            if (userId is null)
                return Results.Unauthorized();

            var errors = new Dictionary<string, string[]>();
            if (dto.Rating is < 1 or > 5)
                errors["rating"] = ["Rating must be between 1 and 5."];
            if (dto.ReviewText?.Length > 1000)
                errors["reviewText"] = ["ReviewText must be at most 1000 characters."];
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var request = await db.Requests.AsNoTracking()
                .FirstOrDefaultAsync(r => r.RequestId == requestId && r.CustomerId == userId.Value, ct);
            if (request is null)
                return Results.NotFound();

            if (request.Status != RequestStatus.Completed)
                return Results.Conflict(new { error = "A review is allowed only after the request is completed." });

            if (request.AssignedTechnicianId is null)
                return Results.Conflict(new { error = "The request has no assigned technician." });

            var technicianId = request.AssignedTechnicianId.Value;
            if (await db.Reviews.AnyAsync(r => r.RequestId == requestId, ct))
                return Results.Conflict(new { error = "This request has already been reviewed." });

            var review = new Review
            {
                ReviewId = Guid.NewGuid(),
                RequestId = requestId,
                CustomerId = userId.Value,
                TechnicianId = technicianId,
                Rating = dto.Rating,
                ReviewText = string.IsNullOrWhiteSpace(dto.ReviewText) ? null : dto.ReviewText.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await using var tx = await db.Database.BeginTransactionAsync(ct);
            db.Reviews.Add(review);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(new { error = "This request has already been reviewed." });
            }

            var stats = await db.Reviews
                .Where(r => r.TechnicianId == technicianId)
                .GroupBy(r => r.TechnicianId)
                .Select(g => new { Count = g.Count(), Average = g.Average(r => (int)r.Rating) })
                .FirstAsync(ct);

            await db.Technicians
                .Where(t => t.TechnicianId == technicianId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RatingCount, stats.Count)
                    .SetProperty(t => t.AverageRating, (decimal)Math.Round(stats.Average, 2)), ct);

            await tx.CommitAsync(ct);

            return Results.Created($"/reviews/{review.ReviewId}", ToResponse(review));
        })
            .WithName("CreateReview")
            .WithTags("Reviews")
            .WithSummary("Step 5: review the assigned technician after the request is Completed")
            .Produces<ReviewResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization(p => p.RequireRole("Customer"));

        app.MapGet("/technicians/{technicianId:guid}/reviews", async (
            Guid technicianId,
            Sany3yDbContext db,
            CancellationToken ct) =>
        {
            var reviews = await db.Reviews.AsNoTracking()
                .Where(r => r.TechnicianId == technicianId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync(ct);

            return Results.Ok(reviews.Select(ToResponse).ToArray());
        })
            .WithName("GetTechnicianReviews")
            .WithTags("Reviews")
            .WithSummary("List reviews for a technician")
            .Produces<ReviewResponse[]>(StatusCodes.Status200OK);
    }
}
