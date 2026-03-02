using Barbershop.Application.Contracts;
using Barbershop.Domain.Common;
using Barbershop.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Infrastructure.Persistence;

public sealed class BarbershopDbContext : DbContext, IApplicationDbContext
{
    public BarbershopDbContext(DbContextOptions<BarbershopDbContext> options)
        : base(options)
    {
    }

    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<BarberProfile> Barbers => Set<BarberProfile>();
    public DbSet<CustomerProfile> Customers => Set<CustomerProfile>();
    public DbSet<CatalogService> Services => Set<CatalogService>();
    public DbSet<Combo> Combos => Set<Combo>();
    public DbSet<ComboItem> ComboItems => Set<ComboItem>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ScheduleConfig> ScheduleConfigs => Set<ScheduleConfig>();
    public DbSet<TimeBlock> TimeBlocks => Set<TimeBlock>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
    public DbSet<NotificationLog> Notifications => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.ToTable("users");
            entity.HasIndex(x => x.Email).IsUnique();
            entity.Property(x => x.Email).HasMaxLength(200);
            entity.Property(x => x.FullName).HasMaxLength(120);
            entity.Property(x => x.PhoneNumber).HasMaxLength(25);
            entity.Property(x => x.PasswordHash).HasMaxLength(500);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.ToTable("refresh_tokens");
            entity.HasIndex(x => x.Token).IsUnique();
            entity.Property(x => x.Token).HasMaxLength(300);
            entity.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BarberProfile>(entity =>
        {
            entity.ToTable("barbers");
            entity.Property(x => x.DisplayName).HasMaxLength(120);
            entity.Property(x => x.Specialty).HasMaxLength(120);
            entity.Property(x => x.Bio).HasMaxLength(500);
            entity.Property(x => x.PhotoBytes).HasColumnType("bytea");
            entity.Property(x => x.PhotoContentType).HasMaxLength(100);
            entity.HasOne(x => x.User)
                .WithOne(x => x.BarberProfile)
                .HasForeignKey<BarberProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CustomerProfile>(entity =>
        {
            entity.ToTable("customers");
            entity.Property(x => x.Notes).HasMaxLength(500);
            entity.Property(x => x.PhotoBytes).HasColumnType("bytea");
            entity.Property(x => x.PhotoContentType).HasMaxLength(100);
            entity.HasOne(x => x.User)
                .WithOne(x => x.CustomerProfile)
                .HasForeignKey<CustomerProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CatalogService>(entity =>
        {
            entity.ToTable("services");
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.Price).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Combo>(entity =>
        {
            entity.ToTable("combos");
            entity.Property(x => x.Name).HasMaxLength(120);
            entity.Property(x => x.Description).HasMaxLength(500);
            entity.Property(x => x.DiscountValue).HasPrecision(10, 2);
            entity.Property(x => x.FinalPrice).HasPrecision(10, 2);
        });

        modelBuilder.Entity<ComboItem>(entity =>
        {
            entity.ToTable("combo_items");
            entity.HasOne(x => x.Combo)
                .WithMany(x => x.Items)
                .HasForeignKey(x => x.ComboId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Service)
                .WithMany(x => x.ComboItems)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Coupon>(entity =>
        {
            entity.ToTable("coupons");
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Code).HasMaxLength(40);
            entity.Property(x => x.Description).HasMaxLength(250);
            entity.Property(x => x.DiscountValue).HasPrecision(10, 2);
            entity.Property(x => x.MinimumOrderValue).HasPrecision(10, 2);
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.ToTable("appointments");
            entity.HasIndex(x => x.ReferenceCode).IsUnique();
            entity.Property(x => x.ReferenceCode).HasMaxLength(40);
            entity.Property(x => x.GrossPrice).HasPrecision(10, 2);
            entity.Property(x => x.DiscountAmount).HasPrecision(10, 2);
            entity.Property(x => x.NetPrice).HasPrecision(10, 2);
            entity.Property(x => x.Notes).HasMaxLength(500);
            entity.Property(x => x.CancellationReason).HasMaxLength(300);
            entity.HasOne(x => x.Customer)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Barber)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.BarberId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Combo)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.ComboId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Coupon)
                .WithMany(x => x.Appointments)
                .HasForeignKey(x => x.CouponId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ScheduleConfig>(entity =>
        {
            entity.ToTable("schedule_configs");
            entity.HasIndex(x => new { x.BarberId, x.DayOfWeek }).IsUnique();
            entity.HasOne(x => x.Barber)
                .WithMany(x => x.ScheduleConfigs)
                .HasForeignKey(x => x.BarberId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TimeBlock>(entity =>
        {
            entity.ToTable("time_blocks");
            entity.Property(x => x.Reason).HasMaxLength(250);
            entity.HasOne(x => x.Barber)
                .WithMany(x => x.TimeBlocks)
                .HasForeignKey(x => x.BarberId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.ToTable("reviews");
            entity.Property(x => x.Comment).HasMaxLength(500);
            entity.HasIndex(x => x.AppointmentId).IsUnique();
            entity.HasOne(x => x.Appointment)
                .WithOne(x => x.Review)
                .HasForeignKey<Review>(x => x.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Barber)
                .WithMany(x => x.Reviews)
                .HasForeignKey(x => x.BarberId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Customer)
                .WithMany(x => x.Reviews)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WaitlistEntry>(entity =>
        {
            entity.ToTable("waitlist_entries");
            entity.HasOne(x => x.Customer)
                .WithMany(x => x.WaitlistEntries)
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.PreferredBarber)
                .WithMany()
                .HasForeignKey(x => x.PreferredBarberId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Service)
                .WithMany(x => x.WaitlistEntries)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Combo)
                .WithMany(x => x.WaitlistEntries)
                .HasForeignKey(x => x.ComboId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotificationLog>(entity =>
        {
            entity.ToTable("notifications");
            entity.Property(x => x.Message).HasMaxLength(500);
            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(x => x.Appointment)
                .WithMany(x => x.Notifications)
                .HasForeignKey(x => x.AppointmentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                if (entry.Entity.CreatedAtUtc == default)
                {
                    entry.Entity.CreatedAtUtc = utcNow;
                }
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = utcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
