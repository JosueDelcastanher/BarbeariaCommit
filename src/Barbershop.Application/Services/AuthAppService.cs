using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Auth;
using Barbershop.Domain.Entities;
using Barbershop.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Application.Services;

public sealed class AuthAppService : IAuthService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordService _passwordService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IValidator<RegisterCustomerRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly IValidator<UpdateProfileRequest> _updateProfileValidator;

    public AuthAppService(
        IApplicationDbContext dbContext,
        IPasswordService passwordService,
        IJwtTokenService jwtTokenService,
        IValidator<RegisterCustomerRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        IValidator<UpdateProfileRequest> updateProfileValidator)
    {
        _dbContext = dbContext;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _updateProfileValidator = updateProfileValidator;
    }

    public async Task<AuthResponse> RegisterCustomerAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default)
    {
        await _registerValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedEmail = NormalizeEmail(request.Email);
        var emailExists = await _dbContext.Users.AnyAsync(x => x.Email == normalizedEmail, cancellationToken);
        if (emailExists)
        {
            throw new InvalidOperationException("The informed e-mail is already in use.");
        }

        var user = new AppUser
        {
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            PasswordHash = _passwordService.HashPassword(request.Password),
            Role = UserRole.Customer
        };

        var customer = new CustomerProfile
        {
            User = user
        };

        user.CustomerProfile = customer;

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        await _loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedEmail = NormalizeEmail(request.Email);
        var user = await LoadUserWithProfilesAsync(normalizedEmail, cancellationToken);
        if (user is null || !user.IsActive || !_passwordService.VerifyPassword(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default)
    {
        var refreshToken = await _dbContext.RefreshTokens
            .Include(x => x.User)
                .ThenInclude(x => x!.BarberProfile)
            .Include(x => x.User)
                .ThenInclude(x => x!.CustomerProfile)
            .SingleOrDefaultAsync(x => x.Token == request.RefreshToken, cancellationToken);

        if (refreshToken?.User is null || !refreshToken.IsActive)
        {
            throw new UnauthorizedAccessException("Refresh token is invalid or expired.");
        }

        refreshToken.RevokedAtUtc = DateTime.UtcNow;

        var tokenEnvelope = await _jwtTokenService.CreateTokensAsync(refreshToken.User, cancellationToken);
        refreshToken.ReplacedByToken = tokenEnvelope.RefreshToken;

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = refreshToken.UserId,
            Token = tokenEnvelope.RefreshToken,
            ExpiresAtUtc = tokenEnvelope.RefreshTokenExpiresAtUtc
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            tokenEnvelope.AccessToken,
            tokenEnvelope.RefreshToken,
            tokenEnvelope.ExpiresAtUtc,
            MapUserProfile(refreshToken.User));
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .Include(x => x.BarberProfile)
            .Include(x => x.CustomerProfile)
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        return MapUserProfile(user);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        await _updateProfileValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await _dbContext.Users
            .Include(x => x.CustomerProfile)
            .Include(x => x.BarberProfile)
            .SingleOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            throw new KeyNotFoundException("User not found.");
        }

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = request.PhoneNumber.Trim();
        user.UpdatedAtUtc = DateTime.UtcNow;

        if (user.CustomerProfile is not null)
        {
            user.CustomerProfile.Notes = request.Notes?.Trim() ?? string.Empty;
            ApplyCustomerPhoto(user.CustomerProfile, request.PhotoDataUrl);
            user.CustomerProfile.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapUserProfile(user);
    }

    private async Task<AuthResponse> IssueTokensAsync(AppUser user, CancellationToken cancellationToken)
    {
        var tokenEnvelope = await _jwtTokenService.CreateTokensAsync(user, cancellationToken);

        _dbContext.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = tokenEnvelope.RefreshToken,
            ExpiresAtUtc = tokenEnvelope.RefreshTokenExpiresAtUtc
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new AuthResponse(
            tokenEnvelope.AccessToken,
            tokenEnvelope.RefreshToken,
            tokenEnvelope.ExpiresAtUtc,
            MapUserProfile(user));
    }

    private async Task<AppUser?> LoadUserWithProfilesAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        return await _dbContext.Users
            .Include(x => x.BarberProfile)
            .Include(x => x.CustomerProfile)
            .SingleOrDefaultAsync(x => x.Email == normalizedEmail, cancellationToken);
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static UserProfileDto MapUserProfile(AppUser user)
    {
        return new UserProfileDto(
            user.Id,
            user.FullName,
            user.Email,
            user.PhoneNumber,
            user.Role.ToString(),
            user.CustomerProfile?.Notes,
            BuildPhotoDataUrl(user),
            user.BarberProfile?.Id,
            user.CustomerProfile?.Id,
            user.CustomerProfile?.LoyaltyPoints ?? 0);
    }

    private static void ApplyCustomerPhoto(CustomerProfile customer, string? photoDataUrl)
    {
        if (string.IsNullOrWhiteSpace(photoDataUrl))
        {
            customer.PhotoBytes = null;
            customer.PhotoContentType = null;
            return;
        }

        var separatorIndex = photoDataUrl.IndexOf(',');
        if (!photoDataUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase) || separatorIndex < 0)
        {
            throw new InvalidOperationException("Invalid photo payload.");
        }

        var metadata = photoDataUrl.Substring(5, separatorIndex - 5);
        var contentType = metadata.Split(';', StringSplitOptions.RemoveEmptyEntries)[0];
        var base64 = photoDataUrl[(separatorIndex + 1)..];

        customer.PhotoBytes = Convert.FromBase64String(base64);
        customer.PhotoContentType = string.IsNullOrWhiteSpace(contentType) ? "image/png" : contentType;
    }

    private static string? BuildPhotoDataUrl(AppUser user)
    {
        if (user.CustomerProfile?.PhotoBytes is { Length: > 0 })
        {
            var contentType = string.IsNullOrWhiteSpace(user.CustomerProfile.PhotoContentType)
                ? "image/png"
                : user.CustomerProfile.PhotoContentType;

            return $"data:{contentType};base64,{Convert.ToBase64String(user.CustomerProfile.PhotoBytes)}";
        }

        if (user.BarberProfile?.PhotoBytes is { Length: > 0 })
        {
            var contentType = string.IsNullOrWhiteSpace(user.BarberProfile.PhotoContentType)
                ? "image/png"
                : user.BarberProfile.PhotoContentType;

            return $"data:{contentType};base64,{Convert.ToBase64String(user.BarberProfile.PhotoBytes)}";
        }

        return null;
    }
}
