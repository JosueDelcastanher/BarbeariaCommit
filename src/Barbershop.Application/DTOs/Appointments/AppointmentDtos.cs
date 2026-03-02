using Barbershop.Domain.Enums;

namespace Barbershop.Application.DTOs.Appointments;

public sealed record AppointmentCreateRequest(
    Guid CustomerUserId,
    Guid? BarberId,
    DateOnly Date,
    TimeOnly StartTime,
    Guid? ServiceId,
    Guid? ComboId,
    string? CouponCode,
    string? Notes,
    bool AddToWaitlistIfUnavailable);

public sealed record AppointmentRescheduleRequest(
    Guid RequestUserId,
    DateOnly Date,
    TimeOnly StartTime,
    Guid? BarberId);

public sealed record AppointmentStatusChangeRequest(
    Guid RequestUserId,
    AppointmentStatus Status,
    string? Reason);

public sealed record PaymentStatusUpdateRequest(
    Guid RequestUserId,
    PaymentStatus PaymentStatus);

public sealed record AppointmentQuery(
    int Page = 1,
    int PageSize = 20,
    Guid? UserId = null,
    Guid? BarberId = null,
    DateOnly? Date = null,
    AppointmentStatus? Status = null);

public sealed record AppointmentDto(
    Guid Id,
    string ReferenceCode,
    Guid CustomerId,
    string CustomerName,
    Guid BarberId,
    string BarberName,
    Guid? ServiceId,
    string? ServiceName,
    Guid? ComboId,
    string? ComboName,
    AppointmentStatus Status,
    PaymentStatus PaymentStatus,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    decimal GrossPrice,
    decimal DiscountAmount,
    decimal NetPrice,
    string? Notes,
    string? CancellationReason);

public sealed record WaitlistCreateRequest(
    Guid CustomerUserId,
    Guid? PreferredBarberId,
    Guid? ServiceId,
    Guid? ComboId,
    DateOnly PreferredDate);

public sealed record WaitlistDto(
    Guid Id,
    Guid CustomerId,
    Guid? PreferredBarberId,
    Guid? ServiceId,
    Guid? ComboId,
    DateOnly PreferredDate,
    WaitlistStatus Status);

public sealed record ReviewCreateRequest(int Rating, string Comment);

public sealed record ReviewDto(
    Guid Id,
    Guid AppointmentId,
    Guid BarberId,
    Guid CustomerId,
    int Rating,
    string Comment,
    DateTime CreatedAtUtc);
