using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sany3y.Api.Data;
using Sany3y.Api.dtos;
using Sany3y.Api.Models;
using Sany3y.Api.Services;
using static Sany3y.Api.Endpoints.EndpointHelpers;

namespace Sany3y.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/auth").WithTags("Auth");

        // POST /auth/signup/client
        group.MapPost("/signup/client", async (
            SignupClientRequest dto,
            Sany3yDbContext db,
            IPasswordHasher<User> hasher,
            TokenService tokens,
            CancellationToken ct) =>
        {
            var errors = ValidateBaseSignup(dto.FullName, dto.PhoneNumber, dto.Email, dto.Password);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var phone = dto.PhoneNumber.Trim();
            var email = NormalizeEmail(dto.Email);

            var conflict = await CheckDuplicatesAsync(db, phone, email, ct);
            if (conflict is not null)
                return conflict;

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Role = UserRole.Customer,
                FullName = dto.FullName.Trim(),
                PhoneNumber = phone,
                Email = email
            };
            user.PasswordHash = hasher.HashPassword(user, dto.Password);

            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(new { error = "This phone number or email is already registered." });
            }

            return Results.Created($"/auth/users/{user.UserId}", new LoginResponse(tokens.CreateToken(user), ToResponse(user)));
        })
            .WithName("SignupClient")
            .WithSummary("Register a client account and receive a JWT")
            .Produces<LoginResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        // POST /auth/signup/technician
        group.MapPost("/signup/technician", async (
            SignupTechnicianRequest dto,
            Sany3yDbContext db,
            IPasswordHasher<User> hasher,
            TokenService tokens,
            CancellationToken ct) =>
        {
            var errors = ValidateBaseSignup(dto.FullName, dto.PhoneNumber, dto.Email, dto.Password);

            if (!ServiceCatalog.IsValidCategory(dto.CategoryCode))
                errors["categoryCode"] = ["A valid service category code is required."];

            if (dto.YearsExperience is < 0 or > 60)
                errors["yearsExperience"] = ["Years of experience must be between 0 and 60."];

            var hasLat = dto.Latitude.HasValue;
            var hasLng = dto.Longitude.HasValue;
            if (hasLat != hasLng || (hasLat && !IsValidCoordinates(dto.Latitude!.Value, dto.Longitude!.Value)))
                errors["location"] = ["Provide both valid latitude (-90..90) and longitude (-180..180), or neither."];

            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var phone = dto.PhoneNumber.Trim();
            var email = NormalizeEmail(dto.Email);

            var conflict = await CheckDuplicatesAsync(db, phone, email, ct);
            if (conflict is not null)
                return conflict;

            var user = new User
            {
                UserId = Guid.NewGuid(),
                Role = UserRole.Technician,
                FullName = dto.FullName.Trim(),
                PhoneNumber = phone,
                Email = email
            };
            user.PasswordHash = hasher.HashPassword(user, dto.Password);

            var technician = new Technician
            {
                TechnicianId = user.UserId,
                CategoryCode = dto.CategoryCode,
                YearsExperience = dto.YearsExperience,
                IsOnline = dto.IsOnline == true,
                LastKnownLatitude = dto.Latitude,
                LastKnownLongitude = dto.Longitude,
                LocationUpdatedAt = hasLat ? DateTime.UtcNow : null,
                User = user
            };

            db.Users.Add(user);
            db.Technicians.Add(technician);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                return Results.Conflict(new { error = "This phone number or email is already registered." });
            }

            return Results.Created($"/auth/users/{user.UserId}", new LoginResponse(tokens.CreateToken(user), ToResponse(user)));
        })
            .WithName("SignupTechnician")
            .WithSummary("Register a technician with a service category and receive a JWT")
            .Produces<LoginResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        // POST /auth/login
        group.MapPost("/login", async (
            LoginRequest dto,
            Sany3yDbContext db,
            IPasswordHasher<User> hasher,
            TokenService tokens,
            CancellationToken ct) =>
        {
            var identifier = (!string.IsNullOrWhiteSpace(dto.PhoneNumber) ? dto.PhoneNumber : dto.Email)?.Trim();
            if (string.IsNullOrEmpty(identifier) || string.IsNullOrEmpty(dto.Password))
                return Results.Unauthorized();

            User? user;
            if (identifier.Contains('@'))
            {
                var email = NormalizeEmail(identifier);
                user = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
            }
            else
            {
                user = await db.Users.FirstOrDefaultAsync(u => u.PhoneNumber == identifier, ct);
            }

            // Same response for "unknown user" and "wrong password".
            if (user is null || !user.IsActive ||
                hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
                return Results.Unauthorized();

            if (user.Role == UserRole.Technician)
                user.Technician = await db.Technicians.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.TechnicianId == user.UserId, ct);

            return Results.Ok(new LoginResponse(tokens.CreateToken(user), ToResponse(user)));
        })
            .WithName("Login")
            .WithSummary("Log in with phone number or email and password")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized);
    }

    private static string? NormalizeEmail(string? email) =>
        string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant();

    private static Dictionary<string, string[]> ValidateBaseSignup(string fullName, string phoneNumber, string? email, string password)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(fullName))
            errors["fullName"] = ["Full name is required."];

        if (string.IsNullOrWhiteSpace(phoneNumber))
            errors["phoneNumber"] = ["Phone number is required."];

        if (!string.IsNullOrWhiteSpace(email) && new EmailAddressAttribute().IsValid(email.Trim()) == false)
            errors["email"] = ["A valid email address is required."];

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            errors["password"] = ["Password must be at least 8 characters."];

        return errors;
    }

    private static async Task<IResult?> CheckDuplicatesAsync(
        Sany3yDbContext db, string phone, string? email, CancellationToken ct)
    {
        if (await db.Users.AnyAsync(u => u.PhoneNumber == phone, ct))
            return Results.Conflict(new { error = "This phone number is already registered." });

        if (email is not null && await db.Users.AnyAsync(u => u.Email == email, ct))
            return Results.Conflict(new { error = "This email is already registered." });

        return null;
    }
}
