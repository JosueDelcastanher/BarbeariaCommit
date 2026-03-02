using System.Security.Claims;

namespace Barbershop.Api.Infrastructure;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetRequiredUserId(this ClaimsPrincipal principal)
    {
        var rawValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(rawValue, out var userId))
        {
            throw new UnauthorizedAccessException("The current user identifier could not be resolved from the token.");
        }

        return userId;
    }

    public static Guid? GetOptionalGuidClaim(this ClaimsPrincipal principal, string claimType)
    {
        var rawValue = principal.FindFirstValue(claimType);
        return Guid.TryParse(rawValue, out var parsedValue) ? parsedValue : null;
    }
}
