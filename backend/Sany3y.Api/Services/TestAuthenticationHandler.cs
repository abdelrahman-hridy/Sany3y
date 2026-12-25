using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sany3y.Api.Data;
using Sany3y.Api.Models;

namespace Sany3y.Api.Services;

/// <summary>
/// Active only when Auth:RequireToken is false. Always authenticates the request with a dev
/// identity so .RequireAuthorization()/.RequireRole() and GetUserId/GetRole work unchanged.
/// Select identity with X-Test-Role (Customer, Technician, Technician2) or X-Test-User-Id (any existing user).
/// </summary>
public sealed class TestAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string RoleHeader = "X-Test-Role";
    public const string UserIdHeader = "X-Test-User-Id";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        Guid userId;
        string role;

        if (Request.Headers.TryGetValue(UserIdHeader, out var userIdValues)
            && Guid.TryParse(userIdValues.ToString(), out var requestedId))
        {
            await DevIdentitySeeder.EnsureSeededAsync(Context.RequestServices, Context.RequestAborted);
            using var scope = Context.RequestServices.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Sany3yDbContext>();
            var dbRole = await db.Users.AsNoTracking()
                .Where(u => u.UserId == requestedId)
                .Select(u => (UserRole?)u.Role)
                .FirstOrDefaultAsync(Context.RequestAborted);

            if (dbRole is null)
                return AuthenticateResult.Fail($"Unknown {UserIdHeader}: {requestedId}");

            userId = requestedId;
            role = dbRole.Value.ToString();
        }
        else
        {
            await DevIdentitySeeder.EnsureSeededAsync(Context.RequestServices, Context.RequestAborted);
            var testRole = Request.Headers.TryGetValue(RoleHeader, out var roleValues)
                ? roleValues.ToString()
                : null;
            (userId, role) = DevIdentities.Resolve(testRole);
        }

        var claims = new[]
        {
            new Claim("sub", userId.ToString()),
            new Claim("role", role)
        };
        // Match the JWT scheme's claim types so .RequireRole("Customer"/"Technician") works.
        var identity = new ClaimsIdentity(claims, SchemeName, nameType: "sub", roleType: "role");
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName);
        return AuthenticateResult.Success(ticket);
    }
}
