namespace Barbershop.Application.DTOs.Barbers;

public sealed record CreateBarberRequest(
    string FullName,
    string Email,
    string Password,
    string PhoneNumber,
    string DisplayName,
    string Specialty,
    string Bio,
    string? PhotoDataUrl,
    int AppointmentBufferMinutes);

public sealed record UpdateBarberRequest(
    string FullName,
    string PhoneNumber,
    string DisplayName,
    string Specialty,
    string Bio,
    string? PhotoDataUrl,
    bool IsActive,
    int AppointmentBufferMinutes);

public sealed record BarberDto(
    Guid BarberId,
    Guid UserId,
    string FullName,
    string DisplayName,
    string Email,
    string PhoneNumber,
    string Specialty,
    string Bio,
    string? PhotoDataUrl,
    bool IsActive,
    int AppointmentBufferMinutes,
    decimal AverageRating,
    int TotalReviews);
