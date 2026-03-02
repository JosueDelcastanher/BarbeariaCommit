using Barbershop.Domain.Common;
using Barbershop.Domain.Enums;

namespace Barbershop.Domain.Entities;

public sealed class Appointment : AuditableEntity
{
    public string ReferenceCode { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public Guid BarberId { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ComboId { get; set; }
    public Guid? CouponId { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public decimal GrossPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal NetPrice { get; set; }
    public int LoyaltyPointsGranted { get; set; }
    public string? Notes { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
    public DateTime? FinalizedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public bool NotificationSent { get; set; }

    public CustomerProfile? Customer { get; set; }
    public BarberProfile? Barber { get; set; }
    public CatalogService? Service { get; set; }
    public Combo? Combo { get; set; }
    public Coupon? Coupon { get; set; }
    public Review? Review { get; set; }
    public ICollection<NotificationLog> Notifications { get; set; } = new List<NotificationLog>();
}

public sealed class ScheduleConfig : AuditableEntity
{
    public Guid? BarberId { get; set; }
    public DayOfWeek DayOfWeek { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsClosed { get; set; }
    public int SlotIntervalMinutes { get; set; } = 15;

    public BarberProfile? Barber { get; set; }
}

public sealed class TimeBlock : AuditableEntity
{
    public Guid? BarberId { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool IsAllDay { get; set; }
    public TimeBlockType Type { get; set; }

    public BarberProfile? Barber { get; set; }
}

public sealed class WaitlistEntry : AuditableEntity
{
    public Guid CustomerId { get; set; }
    public Guid? PreferredBarberId { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? ComboId { get; set; }
    public DateOnly PreferredDate { get; set; }
    public WaitlistStatus Status { get; set; } = WaitlistStatus.Waiting;

    public CustomerProfile? Customer { get; set; }
    public BarberProfile? PreferredBarber { get; set; }
    public CatalogService? Service { get; set; }
    public Combo? Combo { get; set; }
}

public sealed class Review : AuditableEntity
{
    public Guid AppointmentId { get; set; }
    public Guid BarberId { get; set; }
    public Guid CustomerId { get; set; }
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;

    public Appointment? Appointment { get; set; }
    public BarberProfile? Barber { get; set; }
    public CustomerProfile? Customer { get; set; }
}

public sealed class NotificationLog : AuditableEntity
{
    public Guid UserId { get; set; }
    public Guid? AppointmentId { get; set; }
    public NotificationChannel Channel { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool Successful { get; set; }
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;

    public AppUser? User { get; set; }
    public Appointment? Appointment { get; set; }
}
