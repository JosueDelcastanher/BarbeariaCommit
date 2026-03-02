namespace Barbershop.Domain.Enums;

public enum UserRole
{
    Admin = 1,
    Barber = 2,
    Customer = 3
}

public enum AppointmentStatus
{
    Pending = 1,
    Confirmed = 2,
    Cancelled = 3,
    Finalized = 4,
    NoShow = 5
}

public enum PaymentStatus
{
    Unpaid = 1,
    Paid = 2,
    Refunded = 3
}

public enum DiscountType
{
    Percentage = 1,
    FixedAmount = 2
}

public enum TimeBlockType
{
    Break = 1,
    DayOff = 2,
    Holiday = 3,
    Maintenance = 4
}

public enum WaitlistStatus
{
    Waiting = 1,
    Notified = 2,
    Converted = 3,
    Cancelled = 4
}

public enum NotificationChannel
{
    Email = 1,
    WhatsApp = 2
}
