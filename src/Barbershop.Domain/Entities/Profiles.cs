using Barbershop.Domain.Common;

namespace Barbershop.Domain.Entities;

public sealed class BarberProfile : AuditableEntity
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string Bio { get; set; } = string.Empty;
    public byte[]? PhotoBytes { get; set; }
    public string? PhotoContentType { get; set; }
    public bool IsActive { get; set; } = true;
    public int AppointmentBufferMinutes { get; set; }

    public AppUser? User { get; set; }
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<ScheduleConfig> ScheduleConfigs { get; set; } = new List<ScheduleConfig>();
    public ICollection<TimeBlock> TimeBlocks { get; set; } = new List<TimeBlock>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
}

public sealed class CustomerProfile : AuditableEntity
{
    public Guid UserId { get; set; }
    public string Notes { get; set; } = string.Empty;
    public byte[]? PhotoBytes { get; set; }
    public string? PhotoContentType { get; set; }
    public int LoyaltyPoints { get; set; }

    public AppUser? User { get; set; }
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<Review> Reviews { get; set; } = new List<Review>();
    public ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new List<WaitlistEntry>();
}
