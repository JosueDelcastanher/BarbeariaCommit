namespace Barbershop.Application.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "Barbershop.Api";
    public string Audience { get; set; } = "Barbershop.Web";
    public string SecretKey { get; set; } = "change-this-super-secret-key";
    public int AccessTokenMinutes { get; set; } = 60;
    public int RefreshTokenDays { get; set; } = 14;
}

public sealed class BusinessRulesOptions
{
    public const string SectionName = "BusinessRules";

    public int DefaultSlotIntervalMinutes { get; set; } = 15;
    public int MinimumCancellationHours { get; set; } = 2;
    public int LoyaltyPointsPerTenCurrencyUnits { get; set; } = 1;
}
