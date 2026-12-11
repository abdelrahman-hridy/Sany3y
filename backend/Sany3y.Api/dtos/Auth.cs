namespace Sany3y.Api.dtos;

using Sany3y.Api.Models;

/// <summary>Role must be Customer or Technician. CategoryId is required for technicians.</summary>
public record SignupRequest(
    string FullName,
    string PhoneNumber,
    string? Email,
    string Password,
    UserRole Role,
    int? CategoryId
);

public record LoginRequest(string PhoneNumber, string Password);

/// <summary>What the API returns. Never includes PasswordHash.</summary>
public record UserResponse(
    Guid UserId,
    string FullName,
    string PhoneNumber,
    string? Email,
    UserRole Role
);

