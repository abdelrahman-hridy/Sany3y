using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Sany3y.Api.Data;
using Sany3y.Api.Endpoints;
using Sany3y.Api.Models;
using Sany3y.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();

// Keep PascalCase JSON on the wire (matching the existing API) while accepting any casing on input.
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = null;
    options.SerializerOptions.PropertyNameCaseInsensitive = true;
});

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<TokenService>();

builder.Services.AddDbContext<Sany3yDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

var requireToken = builder.Configuration.GetValue("Auth:RequireToken", true);

if (requireToken)
{
    var jwtKey = builder.Configuration["Jwt:Key"]
                 ?? throw new InvalidOperationException("Jwt:Key is not configured.");

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidateAudience = true,
                ValidAudience = builder.Configuration["Jwt:Audience"],
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ValidateLifetime = true,
                NameClaimType = "sub",
                RoleClaimType = "role"
            };
        });
}
else
{
    // Local testing without JWTs: every request is authenticated as a seeded dev identity.
    builder.Services.AddAuthentication(TestAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
            TestAuthenticationHandler.SchemeName, _ => { });
}
builder.Services.AddAuthorization();

// OpenAPI / Swagger documentation (Development only; see middleware below).
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Sany3y API",
        Version = "v1",
        Description = "REST API for on-demand home maintenance: client/technician auth, ML-priced requests, bidding, completion and reviews."
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Copy the Token from POST /auth/login or signup and paste it here (without the 'Bearer ' prefix)."
    });
    options.OperationFilter<BearerSecurityOperationFilter>();
    options.OperationFilter<TestHeaderOperationFilter>();

    var xmlFile = Path.Combine(AppContext.BaseDirectory, "Sany3y.Api.xml");
    if (File.Exists(xmlFile))
        options.IncludeXmlComments(xmlFile);
});

builder.Services.AddHttpClient<IMlPricingClient, MlPricingClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["MlService:BaseUrl"] ?? "http://localhost:8000");
    client.DefaultRequestHeaders.ExpectContinue = false;
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();

if (!requireToken)
{
    try
    {
        await DevIdentitySeeder.EnsureSeededAsync(app.Services);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Dev identity seeding failed; check the database connection and migrations.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Sany3y API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapHealthEndpoints();
app.MapCatalogEndpoints();
app.MapAuthEndpoints();
app.MapRequestEndpoints();
app.MapBidEndpoints();
app.MapReviewEndpoints();

app.Run();
