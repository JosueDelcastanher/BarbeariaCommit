using Barbershop.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Application.Contracts;

public interface IApplicationDbContext
{
    DbSet<AppUser> Users { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<BarberProfile> Barbers { get; }
    DbSet<CustomerProfile> Customers { get; }
    DbSet<CatalogService> Services { get; }
    DbSet<Combo> Combos { get; }
    DbSet<ComboItem> ComboItems { get; }
    DbSet<Appointment> Appointments { get; }
    DbSet<ScheduleConfig> ScheduleConfigs { get; }
    DbSet<TimeBlock> TimeBlocks { get; }
    DbSet<Coupon> Coupons { get; }
    DbSet<Review> Reviews { get; }
    DbSet<WaitlistEntry> WaitlistEntries { get; }
    DbSet<NotificationLog> Notifications { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
