using Sany3y.Api.Models;

namespace Sany3y.Api.dtos;

/// <summary>Client signup: only the base User fields.</summary>
public record SignupClientRequest(
    string FullName,
    string PhoneNumber,
    string? Email,
    string Password);

/// <summary>Technician signup: base User fields plus technician-specific data.</summary>
public record SignupTechnicianRequest(
    string FullName,
    string PhoneNumber,
    string? Email,
    string Password,
    string CategoryCode,
    int? YearsExperience,
    double? Latitude,
    double? Longitude,
    bool? IsOnline);

/// <summary>PhoneNumber may contain either a phone number or an email address; Email is also accepted explicitly.</summary>
public record LoginRequest(string? PhoneNumber, string Password, string? Email = null);

public record TechnicianProfileResponse(
    Guid TechnicianId,
    string CategoryCode,
    int? YearsExperience,
    bool IsOnline,
    decimal AverageRating,
    int RatingCount,
    string VerificationStatus);

public record UserResponse(
    Guid UserId,
    string FullName,
    string PhoneNumber,
    string? Email,
    UserRole Role,
    TechnicianProfileResponse? Technician = null);

public record LoginResponse(string Token, UserResponse User);
