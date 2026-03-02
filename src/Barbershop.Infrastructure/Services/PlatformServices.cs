using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Auth;
using Barbershop.Application.Options;
using Barbershop.Domain.Entities;
using Barbershop.Domain.Enums;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Barbershop.Infrastructure.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _jwtOptions;

    public JwtTokenService(IOptions<JwtOptions> jwtOptions)
    {
        _jwtOptions = jwtOptions.Value;
    }

    public Task<AuthTokenEnvelope> CreateTokensAsync(AppUser user, CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        var accessExpiresAt = utcNow.AddMinutes(_jwtOptions.AccessTokenMinutes);
        var refreshExpiresAt = utcNow.AddDays(_jwtOptions.RefreshTokenDays);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        if (user.BarberProfile is not null)
        {
            claims.Add(new Claim("barber_id", user.BarberProfile.Id.ToString()));
        }

        if (user.CustomerProfile is not null)
        {
            claims.Add(new Claim("customer_id", user.CustomerProfile.Id.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var tokenDescriptor = new JwtSecurityToken(
            _jwtOptions.Issuer,
            _jwtOptions.Audience,
            claims,
            expires: accessExpiresAt,
            signingCredentials: credentials);

        var token = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
        var refreshToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        return Task.FromResult(new AuthTokenEnvelope(token, refreshToken, accessExpiresAt, refreshExpiresAt));
    }
}

public sealed class PasswordService : IPasswordService
{
    private const int Iterations = 120_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    public string HashPassword(string rawPassword)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string rawPassword, string hashedPassword)
    {
        var parts = hashedPassword.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[1]);
        var expectedHash = Convert.FromBase64String(parts[2]);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(rawPassword, salt, iterations, HashAlgorithmName.SHA256, expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}

public sealed class ClockService : IClockService
{
    private readonly Lazy<TimeZoneInfo> _businessTimeZone;

    public ClockService()
    {
        _businessTimeZone = new Lazy<TimeZoneInfo>(ResolveTimeZone);
    }

    public DateTime UtcNow => DateTime.UtcNow;

    public TimeZoneInfo BusinessTimeZone => _businessTimeZone.Value;

    public DateTime ConvertToUtc(DateTime localDateTime)
    {
        if (localDateTime.Kind == DateTimeKind.Utc)
        {
            return localDateTime;
        }

        var unspecified = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, BusinessTimeZone);
    }

    public DateTime ConvertToBusiness(DateTime utcDateTime)
    {
        var utc = utcDateTime.Kind == DateTimeKind.Utc
            ? utcDateTime
            : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);

        return TimeZoneInfo.ConvertTimeFromUtc(utc, BusinessTimeZone);
    }

    private static TimeZoneInfo ResolveTimeZone()
    {
        var supportedIds = new[]
        {
            "America/Sao_Paulo",
            "E. South America Standard Time"
        };

        foreach (var id in supportedIds)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
        }

        return TimeZoneInfo.Utc;
    }
}

public sealed class NotificationService : INotificationService
{
    private readonly IApplicationDbContext _dbContext;

    public NotificationService(IApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SendAppointmentNotificationAsync(AppUser user, string message, NotificationChannel channel, Guid? appointmentId, CancellationToken cancellationToken = default)
    {
        _dbContext.Notifications.Add(new NotificationLog
        {
            UserId = user.Id,
            AppointmentId = appointmentId,
            Channel = channel,
            Message = message,
            Successful = true
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
