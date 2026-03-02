using Barbershop.Domain.Enums;

namespace Barbershop.Application.DTOs.Schedule;

public sealed record ScheduleConfigRequest(
    Guid? BarberId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool IsClosed,
    int SlotIntervalMinutes);

public sealed record ScheduleConfigDto(
    Guid Id,
    Guid? BarberId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool IsClosed,
    int SlotIntervalMinutes);

public sealed record TimeBlockRequest(
    Guid? BarberId,
    DateTime StartsAtLocal,
    DateTime EndsAtLocal,
    string Reason,
    bool IsAllDay,
    TimeBlockType Type);

public sealed record TimeBlockDto(
    Guid Id,
    Guid? BarberId,
    DateTime StartsAtUtc,
    DateTime EndsAtUtc,
    string Reason,
    bool IsAllDay,
    TimeBlockType Type);

public sealed record AvailabilityRequest(
    DateOnly Date,
    Guid? BarberId,
    Guid? ServiceId,
    Guid? ComboId);

public sealed record AvailabilitySlotDto(
    Guid BarberId,
    string BarberName,
    DateTime StartsAtLocal,
    DateTime EndsAtLocal);
