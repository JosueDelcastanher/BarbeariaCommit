using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Appointments;
using Barbershop.Application.DTOs.Common;
using Barbershop.Application.DTOs.Schedule;
using Barbershop.Application.Options;
using Barbershop.Domain.Entities;
using Barbershop.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Barbershop.Application.Services;

public sealed class AppointmentAppService : IAppointmentService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IClockService _clockService;
    private readonly INotificationService _notificationService;
    private readonly IAvailabilityCalculator _availabilityCalculator;
    private readonly BusinessRulesOptions _businessRules;
    private readonly IValidator<AppointmentCreateRequest> _createValidator;
    private readonly IValidator<AppointmentRescheduleRequest> _rescheduleValidator;
    private readonly IValidator<AppointmentStatusChangeRequest> _statusValidator;
    private readonly IValidator<PaymentStatusUpdateRequest> _paymentValidator;
    private readonly IValidator<WaitlistCreateRequest> _waitlistValidator;
    private readonly IValidator<ReviewCreateRequest> _reviewValidator;

    public AppointmentAppService(
        IApplicationDbContext dbContext,
        IClockService clockService,
        INotificationService notificationService,
        IAvailabilityCalculator availabilityCalculator,
        IOptions<BusinessRulesOptions> businessRules,
        IValidator<AppointmentCreateRequest> createValidator,
        IValidator<AppointmentRescheduleRequest> rescheduleValidator,
        IValidator<AppointmentStatusChangeRequest> statusValidator,
        IValidator<PaymentStatusUpdateRequest> paymentValidator,
        IValidator<WaitlistCreateRequest> waitlistValidator,
        IValidator<ReviewCreateRequest> reviewValidator)
    {
        _dbContext = dbContext;
        _clockService = clockService;
        _notificationService = notificationService;
        _availabilityCalculator = availabilityCalculator;
        _businessRules = businessRules.Value;
        _createValidator = createValidator;
        _rescheduleValidator = rescheduleValidator;
        _statusValidator = statusValidator;
        _paymentValidator = paymentValidator;
        _waitlistValidator = waitlistValidator;
        _reviewValidator = reviewValidator;
    }

    public async Task<IReadOnlyCollection<AvailabilitySlotDto>> GetAvailabilityAsync(AvailabilityRequest request, CancellationToken cancellationToken = default)
    {
        return await GetAvailabilityInternalAsync(request, null, cancellationToken);
    }

    public async Task<AppointmentDto> CreateAppointmentAsync(AppointmentCreateRequest request, CancellationToken cancellationToken = default)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var customer = await _dbContext.Customers
            .Include(x => x.User)
            .SingleOrDefaultAsync(x => x.UserId == request.CustomerUserId, cancellationToken);

        if (customer?.User is null)
        {
            throw new KeyNotFoundException("Customer not found.");
        }

        var offering = await ResolveOfferingAsync(request.ServiceId, request.ComboId, cancellationToken);
        var desiredStartLocal = request.Date.ToDateTime(request.StartTime);
        var availability = await GetAvailabilityInternalAsync(
            new AvailabilityRequest(request.Date, request.BarberId, request.ServiceId, request.ComboId),
            null,
            cancellationToken);

        var matchedSlot = availability
            .Where(x => !request.BarberId.HasValue || x.BarberId == request.BarberId.Value)
            .FirstOrDefault(x => x.StartsAtLocal == desiredStartLocal);

        if (matchedSlot is null)
        {
            if (request.AddToWaitlistIfUnavailable)
            {
                await AddToWaitlistAsync(
                    new WaitlistCreateRequest(
                        request.CustomerUserId,
                        request.BarberId,
                        request.ServiceId,
                        request.ComboId,
                        request.Date),
                    cancellationToken);
            }

            throw new InvalidOperationException("The selected slot is not available anymore.");
        }

        var barber = await _dbContext.Barbers
            .Include(x => x.User)
            .SingleAsync(x => x.Id == matchedSlot.BarberId, cancellationToken);

        var (discountAmount, coupon) = await ApplyCouponAsync(request.CouponCode, offering.Price, cancellationToken);
        var appointment = new Appointment
        {
            ReferenceCode = $"APT-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            CustomerId = customer.Id,
            BarberId = barber.Id,
            ServiceId = offering.ServiceId,
            ComboId = offering.ComboId,
            CouponId = coupon?.Id,
            StartsAtUtc = _clockService.ConvertToUtc(matchedSlot.StartsAtLocal),
            EndsAtUtc = _clockService.ConvertToUtc(matchedSlot.EndsAtLocal),
            GrossPrice = offering.Price,
            DiscountAmount = discountAmount,
            NetPrice = decimal.Round(offering.Price - discountAmount, 2),
            Notes = request.Notes?.Trim()
        };

        appointment.Customer = customer;
        appointment.Barber = barber;

        _dbContext.Appointments.Add(appointment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _notificationService.SendAppointmentNotificationAsync(
            customer.User,
            $"Agendamento {appointment.ReferenceCode} criado para {matchedSlot.StartsAtLocal:dd/MM/yyyy HH:mm}.",
            NotificationChannel.WhatsApp,
            appointment.Id,
            cancellationToken);

        var createdAppointment = await _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Customer)
                .ThenInclude(x => x!.User)
            .Include(x => x.Barber)
                .ThenInclude(x => x!.User)
            .Include(x => x.Service)
            .Include(x => x.Combo)
            .SingleAsync(x => x.Id == appointment.Id, cancellationToken);

        return MapAppointment(createdAppointment);
    }

    public async Task<AppointmentDto> RescheduleAppointmentAsync(Guid appointmentId, AppointmentRescheduleRequest request, CancellationToken cancellationToken = default)
    {
        await _rescheduleValidator.ValidateAndThrowAsync(request, cancellationToken);

        var appointment = await _dbContext.Appointments
            .Include(x => x.Customer)
                .ThenInclude(x => x!.User)
            .Include(x => x.Barber)
                .ThenInclude(x => x!.User)
            .Include(x => x.Service)
            .Include(x => x.Combo)
            .SingleOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);

        if (appointment is null)
        {
            throw new KeyNotFoundException("Appointment not found.");
        }

        var requester = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == request.RequestUserId, cancellationToken);
        if (requester is null)
        {
            throw new UnauthorizedAccessException("Requesting user not found.");
        }

        EnsureUserCanManage(requester, appointment);

        if (appointment.Status is AppointmentStatus.Cancelled or AppointmentStatus.Finalized or AppointmentStatus.NoShow)
        {
            throw new InvalidOperationException("This appointment cannot be rescheduled anymore.");
        }

        var targetBarberId = request.BarberId ?? appointment.BarberId;
        var availability = await GetAvailabilityInternalAsync(
            new AvailabilityRequest(request.Date, targetBarberId, appointment.ServiceId, appointment.ComboId),
            appointment.Id,
            cancellationToken);

        var desiredStartLocal = request.Date.ToDateTime(request.StartTime);
        var matchedSlot = availability
            .FirstOrDefault(x => x.BarberId == targetBarberId && x.StartsAtLocal == desiredStartLocal);

        if (matchedSlot is null)
        {
            throw new InvalidOperationException("The requested new slot is unavailable.");
        }

        if (targetBarberId != appointment.BarberId)
        {
            var newBarber = await _dbContext.Barbers
                .Include(x => x.User)
                .SingleAsync(x => x.Id == targetBarberId, cancellationToken);

            appointment.BarberId = newBarber.Id;
            appointment.Barber = newBarber;
        }

        appointment.StartsAtUtc = _clockService.ConvertToUtc(matchedSlot.StartsAtLocal);
        appointment.EndsAtUtc = _clockService.ConvertToUtc(matchedSlot.EndsAtLocal);
        appointment.Status = AppointmentStatus.Pending;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (appointment.Customer?.User is not null)
        {
            await _notificationService.SendAppointmentNotificationAsync(
                appointment.Customer.User,
                $"Agendamento {appointment.ReferenceCode} reagendado para {matchedSlot.StartsAtLocal:dd/MM/yyyy HH:mm}.",
                NotificationChannel.WhatsApp,
                appointment.Id,
                cancellationToken);
        }

        return MapAppointment(appointment);
    }

    public async Task<AppointmentDto> ChangeStatusAsync(Guid appointmentId, AppointmentStatusChangeRequest request, CancellationToken cancellationToken = default)
    {
        await _statusValidator.ValidateAndThrowAsync(request, cancellationToken);

        var appointment = await _dbContext.Appointments
            .Include(x => x.Customer)
                .ThenInclude(x => x!.User)
            .Include(x => x.Barber)
                .ThenInclude(x => x!.User)
            .Include(x => x.Service)
            .Include(x => x.Combo)
            .SingleOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);

        if (appointment is null)
        {
            throw new KeyNotFoundException("Appointment not found.");
        }

        var requester = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == request.RequestUserId, cancellationToken);
        if (requester is null)
        {
            throw new UnauthorizedAccessException("Requesting user not found.");
        }

        EnsureUserCanManage(requester, appointment);

        if (request.Status == AppointmentStatus.Cancelled && requester.Role == UserRole.Customer)
        {
            var minimumAllowed = _clockService.UtcNow.AddHours(_businessRules.MinimumCancellationHours);
            if (appointment.StartsAtUtc <= minimumAllowed)
            {
                throw new InvalidOperationException($"Customer cancellations must happen at least {_businessRules.MinimumCancellationHours} hour(s) in advance.");
            }
        }

        appointment.Status = request.Status;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        switch (request.Status)
        {
            case AppointmentStatus.Confirmed:
                appointment.ConfirmedAtUtc = _clockService.UtcNow;
                break;
            case AppointmentStatus.Cancelled:
                appointment.CancellationReason = request.Reason?.Trim();
                appointment.CancelledAtUtc = _clockService.UtcNow;
                break;
            case AppointmentStatus.Finalized:
                appointment.FinalizedAtUtc = _clockService.UtcNow;
                if (appointment.Customer is not null && appointment.LoyaltyPointsGranted == 0)
                {
                    var factor = _businessRules.LoyaltyPointsPerTenCurrencyUnits <= 0
                        ? 1
                        : _businessRules.LoyaltyPointsPerTenCurrencyUnits;

                    var grantedPoints = (int)Math.Floor(appointment.NetPrice / 10m) * factor;
                    appointment.Customer.LoyaltyPoints += grantedPoints;
                    appointment.Customer.UpdatedAtUtc = DateTime.UtcNow;
                    appointment.LoyaltyPointsGranted = grantedPoints;
                }

                break;
            case AppointmentStatus.NoShow:
                break;
            case AppointmentStatus.Pending:
                break;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (appointment.Customer?.User is not null)
        {
            await _notificationService.SendAppointmentNotificationAsync(
                appointment.Customer.User,
                $"Agendamento {appointment.ReferenceCode} atualizado para {appointment.Status}.",
                NotificationChannel.Email,
                appointment.Id,
                cancellationToken);
        }

        return MapAppointment(appointment);
    }

    public async Task<AppointmentDto> UpdatePaymentStatusAsync(Guid appointmentId, PaymentStatusUpdateRequest request, CancellationToken cancellationToken = default)
    {
        await _paymentValidator.ValidateAndThrowAsync(request, cancellationToken);

        var appointment = await _dbContext.Appointments
            .Include(x => x.Customer)
                .ThenInclude(x => x!.User)
            .Include(x => x.Barber)
                .ThenInclude(x => x!.User)
            .Include(x => x.Service)
            .Include(x => x.Combo)
            .SingleOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);

        if (appointment is null)
        {
            throw new KeyNotFoundException("Appointment not found.");
        }

        var requester = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == request.RequestUserId, cancellationToken);
        if (requester is null || requester.Role == UserRole.Customer)
        {
            throw new UnauthorizedAccessException("Only admin or barber can update payment status.");
        }

        appointment.PaymentStatus = request.PaymentStatus;
        appointment.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapAppointment(appointment);
    }

    public async Task<PagedResult<AppointmentDto>> GetAppointmentsAsync(AppointmentQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Customer)
                .ThenInclude(x => x!.User)
            .Include(x => x.Barber)
                .ThenInclude(x => x!.User)
            .Include(x => x.Service)
            .Include(x => x.Combo)
            .AsQueryable();

        if (query.UserId.HasValue)
        {
            baseQuery = baseQuery.Where(x =>
                x.Customer!.UserId == query.UserId.Value ||
                x.Barber!.UserId == query.UserId.Value);
        }

        if (query.BarberId.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.BarberId == query.BarberId.Value);
        }

        if (query.Date.HasValue)
        {
            var dayStartLocal = query.Date.Value.ToDateTime(TimeOnly.MinValue);
            var dayEndLocal = dayStartLocal.AddDays(1);
            var dayStartUtc = _clockService.ConvertToUtc(dayStartLocal);
            var dayEndUtc = _clockService.ConvertToUtc(dayEndLocal);

            baseQuery = baseQuery.Where(x => x.StartsAtUtc < dayEndUtc && x.EndsAtUtc > dayStartUtc);
        }

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.Status == query.Status.Value);
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;
        var totalCount = await baseQuery.CountAsync(cancellationToken);

        var items = await baseQuery
            .OrderBy(x => x.StartsAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<AppointmentDto>(items.Select(MapAppointment).ToList(), page, pageSize, totalCount);
    }

    public async Task<WaitlistDto> AddToWaitlistAsync(WaitlistCreateRequest request, CancellationToken cancellationToken = default)
    {
        await _waitlistValidator.ValidateAndThrowAsync(request, cancellationToken);

        var customer = await _dbContext.Customers
            .SingleOrDefaultAsync(x => x.UserId == request.CustomerUserId, cancellationToken);

        if (customer is null)
        {
            throw new KeyNotFoundException("Customer not found.");
        }

        await ResolveOfferingAsync(request.ServiceId, request.ComboId, cancellationToken);

        var entity = new WaitlistEntry
        {
            CustomerId = customer.Id,
            PreferredBarberId = request.PreferredBarberId,
            ServiceId = request.ServiceId,
            ComboId = request.ComboId,
            PreferredDate = request.PreferredDate
        };

        _dbContext.WaitlistEntries.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new WaitlistDto(
            entity.Id,
            entity.CustomerId,
            entity.PreferredBarberId,
            entity.ServiceId,
            entity.ComboId,
            entity.PreferredDate,
            entity.Status);
    }

    public async Task<ReviewDto> CreateReviewAsync(Guid appointmentId, Guid customerUserId, ReviewCreateRequest request, CancellationToken cancellationToken = default)
    {
        await _reviewValidator.ValidateAndThrowAsync(request, cancellationToken);

        var appointment = await _dbContext.Appointments
            .Include(x => x.Customer)
            .SingleOrDefaultAsync(x => x.Id == appointmentId, cancellationToken);

        if (appointment?.Customer is null)
        {
            throw new KeyNotFoundException("Appointment not found.");
        }

        if (appointment.Customer.UserId != customerUserId)
        {
            throw new UnauthorizedAccessException("This review can only be created by the appointment customer.");
        }

        if (appointment.Status != AppointmentStatus.Finalized)
        {
            throw new InvalidOperationException("Only finalized appointments can be reviewed.");
        }

        var reviewExists = await _dbContext.Reviews.AnyAsync(x => x.AppointmentId == appointmentId, cancellationToken);
        if (reviewExists)
        {
            throw new InvalidOperationException("This appointment already has a review.");
        }

        var review = new Review
        {
            AppointmentId = appointment.Id,
            BarberId = appointment.BarberId,
            CustomerId = appointment.CustomerId,
            Rating = request.Rating,
            Comment = request.Comment.Trim()
        };

        _dbContext.Reviews.Add(review);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ReviewDto(
            review.Id,
            review.AppointmentId,
            review.BarberId,
            review.CustomerId,
            review.Rating,
            review.Comment,
            review.CreatedAtUtc);
    }

    private async Task<IReadOnlyCollection<AvailabilitySlotDto>> GetAvailabilityInternalAsync(
        AvailabilityRequest request,
        Guid? excludedAppointmentId,
        CancellationToken cancellationToken)
    {
        EnsureOfferingSelection(request.ServiceId, request.ComboId);

        var offering = await ResolveOfferingAsync(request.ServiceId, request.ComboId, cancellationToken);
        var barbersQuery = _dbContext.Barbers
            .AsNoTracking()
            .Include(x => x.User)
            .Where(x => x.IsActive)
            .AsQueryable();

        if (request.BarberId.HasValue)
        {
            barbersQuery = barbersQuery.Where(x => x.Id == request.BarberId.Value);
        }

        var barbers = await barbersQuery
            .OrderBy(x => x.DisplayName)
            .ToListAsync(cancellationToken);

        if (barbers.Count == 0)
        {
            return Array.Empty<AvailabilitySlotDto>();
        }

        var dayStartLocal = request.Date.ToDateTime(TimeOnly.MinValue);
        var dayEndLocal = dayStartLocal.AddDays(1);
        var dayStartUtc = _clockService.ConvertToUtc(dayStartLocal);
        var dayEndUtc = _clockService.ConvertToUtc(dayEndLocal);
        var barberIds = barbers.Select(x => x.Id).ToList();

        var activeStatuses = new[]
        {
            AppointmentStatus.Pending,
            AppointmentStatus.Confirmed,
            AppointmentStatus.Finalized
        };

        var appointments = await _dbContext.Appointments
            .AsNoTracking()
            .Where(x =>
                barberIds.Contains(x.BarberId) &&
                activeStatuses.Contains(x.Status) &&
                x.StartsAtUtc < dayEndUtc &&
                x.EndsAtUtc > dayStartUtc &&
                (!excludedAppointmentId.HasValue || x.Id != excludedAppointmentId.Value))
            .ToListAsync(cancellationToken);

        var blocks = await _dbContext.TimeBlocks
            .AsNoTracking()
            .Where(x =>
                (x.BarberId == null || barberIds.Contains(x.BarberId.Value)) &&
                x.StartsAtUtc < dayEndUtc &&
                x.EndsAtUtc > dayStartUtc)
            .ToListAsync(cancellationToken);

        var schedules = await _dbContext.ScheduleConfigs
            .AsNoTracking()
            .Where(x =>
                x.DayOfWeek == request.Date.DayOfWeek &&
                (x.BarberId == null || barberIds.Contains(x.BarberId.Value)))
            .ToListAsync(cancellationToken);

        var allSlots = new List<AvailabilitySlotDto>();

        foreach (var barber in barbers)
        {
            var schedule = schedules.FirstOrDefault(x => x.BarberId == barber.Id)
                ?? schedules.FirstOrDefault(x => x.BarberId == null);

            if (schedule is null || schedule.IsClosed)
            {
                continue;
            }

            var busyRanges = new List<BusyRange>();

            busyRanges.AddRange(
                appointments
                    .Where(x => x.BarberId == barber.Id)
                    .Select(x => new BusyRange(
                        _clockService.ConvertToBusiness(x.StartsAtUtc),
                        _clockService.ConvertToBusiness(x.EndsAtUtc).AddMinutes(barber.AppointmentBufferMinutes))));

            busyRanges.AddRange(
                blocks
                    .Where(x => x.BarberId == null || x.BarberId == barber.Id)
                    .Select(x => new BusyRange(
                        _clockService.ConvertToBusiness(x.StartsAtUtc),
                        _clockService.ConvertToBusiness(x.EndsAtUtc))));

            var slotInterval = schedule.SlotIntervalMinutes > 0
                ? schedule.SlotIntervalMinutes
                : _businessRules.DefaultSlotIntervalMinutes;

            var slots = _availabilityCalculator.Calculate(new AvailabilityComputationInput(
                request.Date,
                barber.Id,
                barber.DisplayName,
                schedule.StartTime,
                schedule.EndTime,
                slotInterval,
                offering.DurationMinutes,
                busyRanges));

            allSlots.AddRange(slots);
        }

        return allSlots
            .OrderBy(x => x.StartsAtLocal)
            .ThenBy(x => x.BarberName)
            .Take(60)
            .ToList();
    }

    private async Task<OfferingSnapshot> ResolveOfferingAsync(Guid? serviceId, Guid? comboId, CancellationToken cancellationToken)
    {
        EnsureOfferingSelection(serviceId, comboId);

        if (serviceId.HasValue)
        {
            var service = await _dbContext.Services
                .AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == serviceId.Value && x.IsActive, cancellationToken);

            if (service is null)
            {
                throw new KeyNotFoundException("Selected service was not found or is inactive.");
            }

            return new OfferingSnapshot(service.Id, null, service.DurationMinutes, service.Price);
        }

        var combo = await _dbContext.Combos
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == comboId!.Value && x.IsActive, cancellationToken);

        if (combo is null)
        {
            throw new KeyNotFoundException("Selected combo was not found or is inactive.");
        }

        return new OfferingSnapshot(null, combo.Id, combo.TotalDurationMinutes, combo.FinalPrice);
    }

    private async Task<(decimal DiscountAmount, Coupon? Coupon)> ApplyCouponAsync(string? couponCode, decimal grossPrice, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(couponCode))
        {
            return (0m, null);
        }

        var normalizedCode = couponCode.Trim().ToUpperInvariant();
        var coupon = await _dbContext.Coupons.SingleOrDefaultAsync(x => x.Code == normalizedCode, cancellationToken);

        if (coupon is null || !coupon.IsActive)
        {
            throw new InvalidOperationException("Coupon is invalid.");
        }

        var now = _clockService.UtcNow;
        if (coupon.StartsAtUtc > now || coupon.EndsAtUtc < now)
        {
            throw new InvalidOperationException("Coupon is outside its validity window.");
        }

        if (coupon.CurrentUsages >= coupon.MaxUsages)
        {
            throw new InvalidOperationException("Coupon reached its usage limit.");
        }

        if (grossPrice < coupon.MinimumOrderValue)
        {
            throw new InvalidOperationException("Order does not reach the coupon minimum value.");
        }

        var discount = coupon.DiscountType switch
        {
            DiscountType.Percentage => grossPrice * (coupon.DiscountValue / 100m),
            DiscountType.FixedAmount => coupon.DiscountValue,
            _ => 0m
        };

        if (discount > grossPrice)
        {
            discount = grossPrice;
        }

        coupon.CurrentUsages += 1;
        coupon.UpdatedAtUtc = DateTime.UtcNow;

        return (decimal.Round(discount, 2), coupon);
    }

    private static AppointmentDto MapAppointment(Appointment entity)
    {
        return new AppointmentDto(
            entity.Id,
            entity.ReferenceCode,
            entity.CustomerId,
            entity.Customer?.User?.FullName ?? string.Empty,
            entity.BarberId,
            entity.Barber?.DisplayName ?? string.Empty,
            entity.ServiceId,
            entity.Service?.Name,
            entity.ComboId,
            entity.Combo?.Name,
            entity.Status,
            entity.PaymentStatus,
            entity.StartsAtUtc,
            entity.EndsAtUtc,
            entity.GrossPrice,
            entity.DiscountAmount,
            entity.NetPrice,
            entity.Notes,
            entity.CancellationReason);
    }

    private static void EnsureOfferingSelection(Guid? serviceId, Guid? comboId)
    {
        if (!(serviceId.HasValue ^ comboId.HasValue))
        {
            throw new InvalidOperationException("Inform either a service or a combo.");
        }
    }

    private static void EnsureUserCanManage(AppUser requester, Appointment appointment)
    {
        if (requester.Role == UserRole.Admin)
        {
            return;
        }

        if (requester.Role == UserRole.Barber && appointment.Barber?.UserId == requester.Id)
        {
            return;
        }

        if (requester.Role == UserRole.Customer && appointment.Customer?.UserId == requester.Id)
        {
            return;
        }

        throw new UnauthorizedAccessException("You do not have permission to manage this appointment.");
    }

    private sealed record OfferingSnapshot(
        Guid? ServiceId,
        Guid? ComboId,
        int DurationMinutes,
        decimal Price);
}
