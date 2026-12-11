using Sany3y.Api.dtos;
using Sany3y.Api.Models;
namespace Sany3y.Api.Endpoints;


public static class ServiceEndpoints
{
    private static readonly List<Request> requests = [];
    private static readonly List<Bid> bids = [];

    public static void MapServiceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/service");
        var requestId = Guid.Empty;
        //will recive the value from ML-model later
        const decimal benchmarkPrice = 50;
        group.MapPost("/request/initial", (CustomerRequest dto) =>
        {
            var request = new Request
            {
                RequestId = Guid.NewGuid(),
                CustomerId = dto.CustomerId,
                Location = dto.Location,
                CategoryId = dto.CategoryId,
                SubCategoryId = dto.SubCategoryId,
                AvgDistance = dto.AvgDistance,
                AreaLabel = dto.AreaLabel,
            };
            requestId = request.RequestId;
            requests.Add(request);

            return Results.Ok(request);
        });

        group.MapGet("/request/pricePrediction", () => benchmarkPrice);

        group.MapPost("/request/final", (CustomerRequestEnd dto) =>
        {
            if (dto.CustomerOfferPrice > benchmarkPrice * 3 || dto.CustomerOfferPrice < benchmarkPrice * 0.7m)
            {
                return Results.Conflict(new { error = "user price out of limit" });
            }
            var request = requests.Find(req => req.RequestId == requestId);
            request.CustomerOfferPrice = dto.CustomerOfferPrice;

            return Results.Ok(request);
        });

        group.MapPost("/technician/bid", (TechnicianBid dto) =>
        {
            if (dto.Price > benchmarkPrice * 3 || dto.Price < benchmarkPrice * 0.7m)
            {
                return Results.Conflict(new { error = "Technician price out of limit" });
            }
            var bid = new Bid
            {
                BidId = Guid.NewGuid(),
                RequestId = requestId,
                TechnicianId = Guid.Empty,
                Price = dto.Price,
                EtaMinutes = dto.EtaMinutes
            };

            return Results.Ok(bid);
        });
    }

    private static CustomerRequest ToRequestResponse(Request u) =>
        new(u.RequestId, u.CustomerId, u.Location, u.CategoryId, u.SubCategoryId, u.AvgDistance, u.AreaLabel);

}

public static class AuthEndpoints
{
    // Temporary in-memory storage. will Replace with the DbContext when PostgreSQL is connected.
    private static readonly List<User> users = [];
    private static readonly List<Technician> technicians = [];

    // Minimal API handles requests in parallel, so guard the lists.
    private static readonly object gate = new();

    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/auth");

        // POST /auth/signup
        group.MapPost("/signup", (SignupRequest dto) =>
        {
            var errors = ValidateSignup(dto);
            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var phone = dto.PhoneNumber.Trim();
            var email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();

            lock (gate)
            {
                if (users.Any(u => u.PhoneNumber == phone))
                    return Results.Conflict(new { error = "This phone number is already registered." });

                if (email is not null &&
                    users.Any(u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)))
                    return Results.Conflict(new { error = "This email is already registered." });

                var user = new User
                {
                    UserId = Guid.NewGuid(),
                    Role = dto.Role,
                    FullName = dto.FullName.Trim(),
                    PhoneNumber = phone,
                    Email = email,
                    PasswordHash = string.Empty
                };
                user.PasswordHash = dto.Password;
                users.Add(user);

                if (dto.Role == UserRole.Technician)
                {
                    technicians.Add(new Technician
                    {
                        TechnicianId = user.UserId,
                        CategoryId = dto.CategoryId!.Value,
                        User = user
                    });
                }

                return Results.Ok(ToResponse(user));
            }
        });

        // POST /auth/login
        group.MapPost("/login", (LoginRequest dto) =>
        {
            if (string.IsNullOrWhiteSpace(dto.PhoneNumber) || string.IsNullOrEmpty(dto.Password))
                return Results.Unauthorized();

            User? user;
            lock (gate)
            {
                user = users.FirstOrDefault(u => u.PhoneNumber == dto.PhoneNumber.Trim());
            }

            // Same response for "unknown phone" and "wrong password" so attackers can't tell which
            if (user is null || !user.IsActive)
                return Results.Unauthorized();

            if (user.PasswordHash != dto.Password)
                return Results.Unauthorized();

            return Results.Ok(ToResponse(user));
        });
    }

    private static UserResponse ToResponse(User u) =>
        new(u.UserId, u.FullName, u.PhoneNumber, u.Email, u.Role);

    private static Dictionary<string, string[]> ValidateSignup(SignupRequest d)
    {
        var e = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(d.FullName))
            e["fullName"] = ["Full name is required."];

        if (string.IsNullOrWhiteSpace(d.PhoneNumber))
            e["phoneNumber"] = ["Phone number is required."];

        if (string.IsNullOrWhiteSpace(d.Password) || d.Password.Length < 8)
            e["password"] = ["Password must be at least 8 characters."];

        // Nobody can sign up as System
        if (d.Role is not (UserRole.Customer or UserRole.Technician))
            e["role"] = ["Role must be Customer or Technician."];

        if (d.Role == UserRole.Technician && d.CategoryId is null)
            e["categoryId"] = ["Technicians must choose a service category."];

        return e;
    }
}


/*public static class InitialEndpoints
{

    public static void MapGamesEndpoints(this WebApplication app)
    {
        var apiGroup = app.MapGroup("");
        var serviceGroup = app.MapGroup("");
        var technicianGroup = app.MapGroup("");
        var adminGroup = app.MapGroup("");

        //-------------------------------------
        //-----------ADMIN---------------------

        // GET/Admin/Users
        app.MapGet("/Admin/Users", () => users);

        // GET/Admin/Users/Id
        app.MapGet("/Admin/Users/{id}", (int id) => users[id]);

        // DELETE/Profile/
        app.MapDelete("/Admin/Users/{id}", (int id) =>
        {
            users.Remove(users[id]);

            return Results.NoContent();
        });

        //-------------------------------------
        //-----------USER----------------------

        // GET/TechResponse
        app.MapGet("/TechResponse", () => cards);

        // GET/TechResponse/id
        app.MapGet("/TechResponse/{id}", (int id) => cards[id]);

        // POST/Signup
        app.MapPost("Api/Signup", (UserSignup newUser) =>
        {
            User user = new(
                users.Count + 1,
                newUser.FirstName,
                newUser.LastName,
                newUser.Type,
                newUser.Email,
                newUser.Password
            );
            users.Add(user);
            return Results.Json(user, statusCode: StatusCodes.Status201Created);
        });
    }
}*/
