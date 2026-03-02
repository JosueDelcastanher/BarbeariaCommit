using Barbershop.Application.DTOs.Appointments;
using Barbershop.Application.Options;
using Barbershop.Application.Services;
using Barbershop.Application.Validators;
using Barbershop.Domain.Entities;
using Barbershop.Domain.Enums;
using Barbershop.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Barbershop.IntegrationTests;

public sealed class AppointmentBookingIntegrationTests
{
    [Fact]
    public async Task CreateAppointment_ShouldBlockSecondOverlappingAppointment_ForSameBarber()
    {
        var options = new DbContextOptionsBuilder<BarbershopDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new BarbershopDbContext(options);

        var customerUser = new AppUser
        {
            Email = "customer@test.local",
            FullName = "Customer",
            PhoneNumber = "11999990000",
            PasswordHash = "hash",
            Role = UserRole.Customer
        };

        var customer = new CustomerProfile
        {
            User = customerUser
        };
        customerUser.CustomerProfile = customer;

        var barberUser = new AppUser
        {
            Email = "barber@test.local",
            FullName = "Barber",
            PhoneNumber = "11999990001",
            PasswordHash = "hash",
            Role = UserRole.Barber
        };

        var barber = new BarberProfile
        {
            User = barberUser,
            DisplayName = "Rafa"
        };
        barberUser.BarberProfile = barber;

        var service = new CatalogService
        {
            Name = "Corte",
            Description = "Corte simples",
            Price = 50m,
            DurationMinutes = 30
        };

        dbContext.Users.AddRange(customerUser, barberUser);
        dbContext.Services.Add(service);
        dbContext.ScheduleConfigs.Add(new ScheduleConfig
        {
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(18, 0),
            SlotIntervalMinutes = 15
        });

        await dbContext.SaveChangesAsync();

        var sut = new AppointmentAppService(
            dbContext,
            new FakeClockService(),
            new FakeNotificationService(),
            new AvailabilityCalculator(),
            Options.Create(new BusinessRulesOptions()),
            new AppointmentCreateRequestValidator(),
            new AppointmentRescheduleRequestValidator(),
            new AppointmentStatusChangeRequestValidator(),
            new PaymentStatusUpdateRequestValidator(),
            new WaitlistCreateRequestValidator(),
            new ReviewCreateRequestValidator());

        var createRequest = new AppointmentCreateRequest(
            customerUser.Id,
            barber.Id,
            new DateOnly(2026, 3, 2),
            new TimeOnly(10, 0),
            service.Id,
            null,
            null,
            "Smoke test",
            false);

        var firstAppointment = await sut.CreateAppointmentAsync(createRequest);

        Assert.NotEqual(Guid.Empty, firstAppointment.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => sut.CreateAppointmentAsync(createRequest));
    }

    private sealed class FakeClockService : Barbershop.Application.Contracts.IClockService
    {
        public DateTime UtcNow => new(2026, 3, 1, 12, 0, 0, DateTimeKind.Utc);
        public TimeZoneInfo BusinessTimeZone => TimeZoneInfo.Utc;

        public DateTime ConvertToUtc(DateTime localDateTime)
        {
            return DateTime.SpecifyKind(localDateTime, DateTimeKind.Utc);
        }

        public DateTime ConvertToBusiness(DateTime utcDateTime)
        {
            return utcDateTime.Kind == DateTimeKind.Utc
                ? utcDateTime
                : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        }
    }

    private sealed class FakeNotificationService : Barbershop.Application.Contracts.INotificationService
    {
        public Task SendAppointmentNotificationAsync(
            AppUser user,
            string message,
            NotificationChannel channel,
            Guid? appointmentId,
            CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
