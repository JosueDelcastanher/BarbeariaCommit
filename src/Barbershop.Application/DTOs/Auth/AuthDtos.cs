namespace Barbershop.Application.DTOs.Auth;

public sealed record RegisterCustomerRequest(
    string FullName,
    string Email,
    string Password,
    string PhoneNumber);

public sealed record CreateStaffRequest(
    string FullName,
    string Email,
    string Password,
    string PhoneNumber,
    string DisplayName,
    string Specialty,
    string Bio);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshTokenRequest(string RefreshToken);

public sealed record UpdateProfileRequest(string FullName, string PhoneNumber, string? Notes, string? PhotoDataUrl);

public sealed record AuthTokenEnvelope(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    DateTime RefreshTokenExpiresAtUtc);

public sealed record UserProfileDto(
    Guid UserId,
    string FullName,
    string Email,
    string PhoneNumber,
    string Role,
    string? Notes,
    string? PhotoDataUrl,
    Guid? BarberId,
    Guid? CustomerId,
    int LoyaltyPoints);

public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAtUtc,
    UserProfileDto User);
