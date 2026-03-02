using Barbershop.Application.Contracts;
using Barbershop.Domain.Entities;
using Barbershop.Domain.Enums;
using Barbershop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Infrastructure.Seeding;

public sealed class SeedDataInitializer
{
    private readonly BarbershopDbContext _dbContext;
    private readonly IPasswordService _passwordService;

    public SeedDataInitializer(BarbershopDbContext dbContext, IPasswordService passwordService)
    {
        _dbContext = dbContext;
        _passwordService = passwordService;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (await _dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var admin = new AppUser
        {
            Email = "admin@barbershop.local",
            FullName = "Administrador Master",
            PhoneNumber = "11999990000",
            PasswordHash = _passwordService.HashPassword("Admin@123"),
            Role = UserRole.Admin
        };

        var barberOneUser = new AppUser
        {
            Email = "rafael@barbershop.local",
            FullName = "Rafael Costa",
            PhoneNumber = "11999990001",
            PasswordHash = _passwordService.HashPassword("Barber@123"),
            Role = UserRole.Barber
        };

        var barberTwoUser = new AppUser
        {
            Email = "marcos@barbershop.local",
            FullName = "Marcos Lima",
            PhoneNumber = "11999990002",
            PasswordHash = _passwordService.HashPassword("Barber@123"),
            Role = UserRole.Barber
        };

        var barberOne = new BarberProfile
        {
            User = barberOneUser,
            DisplayName = "Rafa",
            Specialty = "Fade e barba",
            Bio = "Especialista em cortes modernos e acabamento.",
            AppointmentBufferMinutes = 5
        };

        var barberTwo = new BarberProfile
        {
            User = barberTwoUser,
            DisplayName = "Marcos",
            Specialty = "Corte clássico",
            Bio = "Atendimento focado em agilidade e padrão premium.",
            AppointmentBufferMinutes = 5
        };

        barberOneUser.BarberProfile = barberOne;
        barberTwoUser.BarberProfile = barberTwo;

        var customerUser = new AppUser
        {
            Email = "cliente@barbershop.local",
            FullName = "Cliente Demo",
            PhoneNumber = "11999990003",
            PasswordHash = _passwordService.HashPassword("Client@123"),
            Role = UserRole.Customer
        };

        var customer = new CustomerProfile
        {
            User = customerUser,
            Notes = "Seed customer for smoke tests."
        };

        customerUser.CustomerProfile = customer;

        var haircut = new CatalogService
        {
            Name = "Corte Tradicional",
            Description = "Corte completo com finalização.",
            Price = 45m,
            DurationMinutes = 45
        };

        var beard = new CatalogService
        {
            Name = "Barba",
            Description = "Modelagem e acabamento de barba.",
            Price = 30m,
            DurationMinutes = 30
        };

        var eyebrow = new CatalogService
        {
            Name = "Sobrancelha",
            Description = "Ajuste de sobrancelha com navalha.",
            Price = 15m,
            DurationMinutes = 15
        };

        var combo = new Combo
        {
            Name = "Corte + Barba",
            Description = "Pacote completo com desconto.",
            DiscountType = DiscountType.Percentage,
            DiscountValue = 10,
            FinalPrice = 67.50m,
            TotalDurationMinutes = 75,
            Items = new List<ComboItem>
            {
                new() { Service = haircut, Quantity = 1 },
                new() { Service = beard, Quantity = 1 }
            }
        };

        var schedules = new List<ScheduleConfig>
        {
            new() { DayOfWeek = DayOfWeek.Monday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(19, 0), SlotIntervalMinutes = 15 },
            new() { DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(19, 0), SlotIntervalMinutes = 15 },
            new() { DayOfWeek = DayOfWeek.Wednesday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(19, 0), SlotIntervalMinutes = 15 },
            new() { DayOfWeek = DayOfWeek.Thursday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(19, 0), SlotIntervalMinutes = 15 },
            new() { DayOfWeek = DayOfWeek.Friday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(19, 0), SlotIntervalMinutes = 15 },
            new() { DayOfWeek = DayOfWeek.Saturday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(14, 0), SlotIntervalMinutes = 15 },
            new() { DayOfWeek = DayOfWeek.Sunday, StartTime = new TimeOnly(0, 0), EndTime = new TimeOnly(0, 0), SlotIntervalMinutes = 15, IsClosed = true }
        };

        _dbContext.Users.AddRange(admin, barberOneUser, barberTwoUser, customerUser);
        _dbContext.Services.AddRange(haircut, beard, eyebrow);
        _dbContext.Combos.Add(combo);
        _dbContext.ScheduleConfigs.AddRange(schedules);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
