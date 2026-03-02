using Barbershop.Domain.Common;
using Barbershop.Domain.Enums;

namespace Barbershop.Domain.Entities;

public sealed class CatalogService : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMinutes { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ComboItem> ComboItems { get; set; } = new List<ComboItem>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new List<WaitlistEntry>();
}

public sealed class Combo : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DiscountType? DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal FinalPrice { get; set; }
    public int TotalDurationMinutes { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<ComboItem> Items { get; set; } = new List<ComboItem>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new List<WaitlistEntry>();
}

public sealed class ComboItem : AuditableEntity
{
    public Guid ComboId { get; set; }
    public Guid ServiceId { get; set; }
    public int Quantity { get; set; } = 1;

    public Combo? Combo { get; set; }
    public CatalogService? Service { get; set; }
}

public sealed class Coupon : AuditableEntity
{
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal MinimumOrderValue { get; set; }
    public int MaxUsages { get; set; }
    public int CurrentUsages { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
