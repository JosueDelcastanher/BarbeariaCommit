using Barbershop.Application.DTOs.Auth;
using Barbershop.Domain.Entities;
using Barbershop.Domain.Enums;

namespace Barbershop.Application.Contracts;

public interface IJwtTokenService
{
    Task<AuthTokenEnvelope> CreateTokensAsync(AppUser user, CancellationToken cancellationToken = default);
}

public interface IPasswordService
{
    string HashPassword(string rawPassword);
    bool VerifyPassword(string rawPassword, string hashedPassword);
}

public interface IClockService
{
    DateTime UtcNow { get; }
    TimeZoneInfo BusinessTimeZone { get; }
    DateTime ConvertToUtc(DateTime localDateTime);
    DateTime ConvertToBusiness(DateTime utcDateTime);
}

public interface INotificationService
{
    Task SendAppointmentNotificationAsync(AppUser user, string message, NotificationChannel channel, Guid? appointmentId, CancellationToken cancellationToken = default);
}
