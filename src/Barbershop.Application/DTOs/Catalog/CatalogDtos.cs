using Barbershop.Domain.Enums;

namespace Barbershop.Application.DTOs.Catalog;

public sealed record ServiceUpsertRequest(
    string Name,
    string Description,
    decimal Price,
    int DurationMinutes,
    bool IsActive);

public sealed record ServiceDto(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    int DurationMinutes,
    bool IsActive);

public sealed record ComboItemRequest(Guid ServiceId, int Quantity);

public sealed record ComboUpsertRequest(
    string Name,
    string Description,
    DiscountType? DiscountType,
    decimal DiscountValue,
    bool IsActive,
    IReadOnlyCollection<ComboItemRequest> Items);

public sealed record ComboItemDto(Guid ServiceId, string ServiceName, int Quantity);

public sealed record ComboDto(
    Guid Id,
    string Name,
    string Description,
    DiscountType? DiscountType,
    decimal DiscountValue,
    decimal FinalPrice,
    int TotalDurationMinutes,
    bool IsActive,
    IReadOnlyCollection<ComboItemDto> Items);

public sealed record CouponUpsertRequest(
    string Code,
    string Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal MinimumOrderValue,
    int MaxUsages,
    DateTime StartsAtLocal,
    DateTime EndsAtLocal,
    bool IsActive);

public sealed record CouponDto(
    Guid Id,
    string Code,
    string Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal MinimumOrderValue,
    int MaxUsages,
    int CurrentUsages,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    bool IsActive);
