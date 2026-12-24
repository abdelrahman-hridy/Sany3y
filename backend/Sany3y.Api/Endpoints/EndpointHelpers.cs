using System.Security.Claims;
using Sany3y.Api.dtos;
using Sany3y.Api.Models;

namespace Sany3y.Api.Endpoints;

internal static class EndpointHelpers
{
    public static Guid? GetUserId(ClaimsPrincipal user)
    {
        var raw = user.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    public static string? GetRole(ClaimsPrincipal user) => user.FindFirstValue("role");

    public static Dictionary<string, string[]> Error(string key, string message) =>
        new() { [key] = [message] };

    public static bool IsValidCoordinates(double latitude, double longitude) =>
        latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;

    public static UserResponse ToResponse(User user) =>
        new(
            user.UserId,
            user.FullName,
            user.PhoneNumber,
            user.Email,
            user.Role,
            user.Technician is null ? null : new TechnicianProfileResponse(
                user.Technician.TechnicianId,
                user.Technician.CategoryCode,
                user.Technician.YearsExperience,
                user.Technician.IsOnline,
                user.Technician.AverageRating,
                user.Technician.RatingCount,
                user.Technician.VerificationStatus.ToString()));

    public static RequestResponse ToResponse(Request request, bool includeExactLocation = true)
    {
        double? lat = includeExactLocation ? request.Latitude : null;
        double? lng = includeExactLocation ? request.Longitude : null;
        return new RequestResponse(
            request.RequestId,
            request.CustomerId,
            request.CategoryCode,
            request.SubCategoryCode,
            request.ZoneClass,
            request.Description,
            lat,
            lng,
            request.DistanceKm,
            request.IsPeakHour,
            request.IsWeekend,
            request.BenchmarkPrice,
            request.PriceRangeMin,
            request.PriceRangeMax,
            request.PredictionId,
            request.ModelVersion,
            request.CustomerOfferPrice,
            request.Status.ToString(),
            request.AcceptedBidId,
            request.AssignedTechnicianId,
            request.CreatedAt,
            request.AcceptedAt,
            request.EndedAt);
    }

    public static BidResponse ToResponse(Bid bid) =>
        new(
            bid.BidId,
            bid.RequestId,
            bid.TechnicianId,
            bid.Technician.User.FullName,
            bid.Technician.AverageRating,
            bid.Technician.RatingCount,
            bid.Price,
            bid.EtaMinutes,
            bid.Status.ToString(),
            bid.CreatedAt,
            bid.UpdatedAt);

    public static ReviewResponse ToResponse(Review review) =>
        new(
            review.ReviewId,
            review.RequestId,
            review.CustomerId,
            review.TechnicianId,
            review.Rating,
            review.ReviewText,
            review.CreatedAt);
}
