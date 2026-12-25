using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sany3y.Api.Data;
using Sany3y.Api.Models;

namespace Sany3y.Api.Services;

/// <summary>
/// Fixed identities used only when Auth:RequireToken is false (local testing without JWTs).
/// They are real rows in Users/Technicians so all foreign keys and role checks behave normally.
/// </summary>
public static class DevIdentities
{
    public static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid TechnicianId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid Technician2Id = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public const string DevPassword = "password123";

    /// <summary>Maps the X-Test-Role header to a seeded dev identity and a JWT-compatible role claim.</summary>
    public static (Guid UserId, string Role) Resolve(string? testRole) =>
        testRole?.Trim().ToLowerInvariant() switch
        {
            "technician2" => (Technician2Id, nameof(UserRole.Technician)),
            "technician" => (TechnicianId, nameof(UserRole.Technician)),
            _ => (CustomerId, nameof(UserRole.Customer))
        };
}

/// <summary>Idempotent seeding of the fixed dev identities, called only when token auth is disabled.</summary>
public static class DevIdentitySeeder
{
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static bool _seeded;

    public static async Task EnsureSeededAsync(IServiceProvider services, CancellationToken ct = default)
    {
        if (_seeded)
            return;

        await Gate.WaitAsync(ct);
        try
        {
            if (_seeded)
                return;

            using var scope = services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Sany3yDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
            await SeedAsync(db, hasher, ct);
            _seeded = true;
        }
        finally
        {
            Gate.Release();
        }
    }

    private static async Task SeedAsync(Sany3yDbContext db, IPasswordHasher<User> hasher, CancellationToken ct)
    {
        var definitions = new (Guid Id, string FullName, string Phone, UserRole Role, string? CategoryCode)[]
        {
            (DevIdentities.CustomerId, "Dev Customer", "01000009991", UserRole.Customer, null),
            (DevIdentities.TechnicianId, "Dev Plumber One", "01000009992", UserRole.Technician, "Plumbing"),
            (DevIdentities.Technician2Id, "Dev Plumber Two", "01000009993", UserRole.Technician, "Plumbing")
        };

        var occupiedIds = await db.Users
            .Where(u => definitions.Select(d => d.Id).Contains(u.UserId))
            .Select(u => u.UserId)
            .ToListAsync(ct);
        var occupiedPhones = await db.Users
            .Where(u => definitions.Select(d => d.Phone).Contains(u.PhoneNumber))
            .Select(u => u.PhoneNumber)
            .ToListAsync(ct);

        foreach (var def in definitions)
        {
            if (occupiedIds.Contains(def.Id) || occupiedPhones.Contains(def.Phone))
                continue;

            var user = new User
            {
                UserId = def.Id,
                Role = def.Role,
                FullName = def.FullName,
                PhoneNumber = def.Phone
            };
            user.PasswordHash = hasher.HashPassword(user, DevIdentities.DevPassword);
            db.Users.Add(user);

            if (def.CategoryCode is not null)
            {
                db.Technicians.Add(new Technician
                {
                    TechnicianId = user.UserId,
                    CategoryCode = def.CategoryCode,
                    IsOnline = true,
                    User = user
                });
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
