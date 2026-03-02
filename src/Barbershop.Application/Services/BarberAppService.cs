using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Barbers;
using Barbershop.Application.DTOs.Common;
using Barbershop.Application.DTOs.Schedule;
using Barbershop.Domain.Entities;
using Barbershop.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace Barbershop.Application.Services;

public sealed class BarberAppService : IBarberService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IPasswordService _passwordService;
    private readonly IClockService _clockService;
    private readonly IValidator<CreateBarberRequest> _createBarberValidator;
    private readonly IValidator<UpdateBarberRequest> _updateBarberValidator;
    private readonly IValidator<ScheduleConfigRequest> _scheduleValidator;
    private readonly IValidator<TimeBlockRequest> _timeBlockValidator;

    public BarberAppService(
        IApplicationDbContext dbContext,
        IPasswordService passwordService,
        IClockService clockService,
        IValidator<CreateBarberRequest> createBarberValidator,
        IValidator<UpdateBarberRequest> updateBarberValidator,
        IValidator<ScheduleConfigRequest> scheduleValidator,
        IValidator<TimeBlockRequest> timeBlockValidator)
    {
        _dbContext = dbContext;
        _passwordService = passwordService;
        _clockService = clockService;
        _createBarberValidator = createBarberValidator;
        _updateBarberValidator = updateBarberValidator;
        _scheduleValidator = scheduleValidator;
        _timeBlockValidator = timeBlockValidator;
    }

    public async Task<PagedResult<BarberDto>> GetBarbersAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Barbers
            .AsNoTracking()
            .Include(x => x.User)
            .Include(x => x.Reviews)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(x =>
                x.DisplayName.ToLower().Contains(search) ||
                x.Specialty.ToLower().Contains(search) ||
                x.User!.FullName.ToLower().Contains(search));
        }

        if (query.ActiveOnly.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.IsActive == query.ActiveOnly.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var items = await baseQuery
            .OrderBy(x => x.DisplayName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<BarberDto>(items.Select(MapBarber).ToList(), page, pageSize, totalCount);
    }

    public async Task<BarberDto> CreateBarberAsync(CreateBarberRequest request, CancellationToken cancellationToken = default)
    {
        await _createBarberValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var emailExists = await _dbContext.Users.AnyAsync(x => x.Email == normalizedEmail, cancellationToken);
        if (emailExists)
        {
            throw new InvalidOperationException("The informed e-mail is already in use.");
        }

        var user = new AppUser
        {
            Email = normalizedEmail,
            PasswordHash = _passwordService.HashPassword(request.Password),
            FullName = request.FullName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            Role = UserRole.Barber
        };

        var barber = new BarberProfile
        {
            User = user,
            DisplayName = request.DisplayName.Trim(),
            Specialty = request.Specialty.Trim(),
            Bio = request.Bio.Trim(),
            AppointmentBufferMinutes = request.AppointmentBufferMinutes
        };

        ApplyPhoto(barber, request.PhotoDataUrl);

        user.BarberProfile = barber;

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapBarber(barber);
    }

    public async Task<BarberDto> UpdateBarberAsync(Guid id, UpdateBarberRequest request, CancellationToken cancellationToken = default)
    {
        await _updateBarberValidator.ValidateAndThrowAsync(request, cancellationToken);

        var barber = await _dbContext.Barbers
            .Include(x => x.User)
            .Include(x => x.Reviews)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (barber?.User is null)
        {
            throw new KeyNotFoundException("Barber not found.");
        }

        barber.User.FullName = request.FullName.Trim();
        barber.User.PhoneNumber = request.PhoneNumber.Trim();
        barber.User.UpdatedAtUtc = DateTime.UtcNow;

        barber.DisplayName = request.DisplayName.Trim();
        barber.Specialty = request.Specialty.Trim();
        barber.Bio = request.Bio.Trim();
        barber.IsActive = request.IsActive;
        barber.AppointmentBufferMinutes = request.AppointmentBufferMinutes;
        barber.UpdatedAtUtc = DateTime.UtcNow;

        ApplyPhoto(barber, request.PhotoDataUrl);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapBarber(barber);
    }

    public async Task<ScheduleConfigDto> UpsertScheduleConfigAsync(ScheduleConfigRequest request, CancellationToken cancellationToken = default)
    {
        await _scheduleValidator.ValidateAndThrowAsync(request, cancellationToken);

        var entity = await _dbContext.ScheduleConfigs.SingleOrDefaultAsync(
            x => x.BarberId == request.BarberId && x.DayOfWeek == request.DayOfWeek,
            cancellationToken);

        if (entity is null)
        {
            entity = new ScheduleConfig
            {
                BarberId = request.BarberId,
                DayOfWeek = request.DayOfWeek,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                IsClosed = request.IsClosed,
                SlotIntervalMinutes = request.SlotIntervalMinutes
            };

            _dbContext.ScheduleConfigs.Add(entity);
        }
        else
        {
            entity.StartTime = request.StartTime;
            entity.EndTime = request.EndTime;
            entity.IsClosed = request.IsClosed;
            entity.SlotIntervalMinutes = request.SlotIntervalMinutes;
            entity.UpdatedAtUtc = DateTime.UtcNow;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ScheduleConfigDto(
            entity.Id,
            entity.BarberId,
            entity.DayOfWeek,
            entity.StartTime,
            entity.EndTime,
            entity.IsClosed,
            entity.SlotIntervalMinutes);
    }

    public async Task<TimeBlockDto> CreateTimeBlockAsync(TimeBlockRequest request, CancellationToken cancellationToken = default)
    {
        await _timeBlockValidator.ValidateAndThrowAsync(request, cancellationToken);

        var entity = new TimeBlock
        {
            BarberId = request.BarberId,
            StartsAtUtc = _clockService.ConvertToUtc(request.StartsAtLocal),
            EndsAtUtc = _clockService.ConvertToUtc(request.EndsAtLocal),
            Reason = request.Reason.Trim(),
            IsAllDay = request.IsAllDay,
            Type = request.Type
        };

        _dbContext.TimeBlocks.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapTimeBlock(entity);
    }

    public async Task<PagedResult<TimeBlockDto>> GetTimeBlocksAsync(Guid? barberId, DateOnly? date, PagedQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.TimeBlocks.AsNoTracking();

        if (barberId.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.BarberId == barberId.Value);
        }

        if (date.HasValue)
        {
            var startLocal = date.Value.ToDateTime(TimeOnly.MinValue);
            var endLocal = startLocal.AddDays(1);
            var startUtc = _clockService.ConvertToUtc(startLocal);
            var endUtc = _clockService.ConvertToUtc(endLocal);

            baseQuery = baseQuery.Where(x => x.StartsAtUtc < endUtc && x.EndsAtUtc > startUtc);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var items = await baseQuery
            .OrderBy(x => x.StartsAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<TimeBlockDto>(items.Select(MapTimeBlock).ToList(), page, pageSize, totalCount);
    }

    private static BarberDto MapBarber(BarberProfile barber)
    {
        var reviewCount = barber.Reviews.Count;
        var average = reviewCount == 0 ? 0 : barber.Reviews.Average(x => x.Rating);

        return new BarberDto(
            barber.Id,
            barber.UserId,
            barber.User?.FullName ?? string.Empty,
            barber.DisplayName,
            barber.User?.Email ?? string.Empty,
            barber.User?.PhoneNumber ?? string.Empty,
            barber.Specialty,
            barber.Bio,
            BuildPhotoDataUrl(barber),
            barber.IsActive,
            barber.AppointmentBufferMinutes,
            decimal.Round((decimal)average, 2),
            reviewCount);
    }

    private static void ApplyPhoto(BarberProfile barber, string? photoDataUrl)
    {
        if (string.IsNullOrWhiteSpace(photoDataUrl))
        {
            barber.PhotoBytes = null;
            barber.PhotoContentType = null;
            return;
        }

        var normalizedPhoto = photoDataUrl.Trim();
        var match = Regex.Match(
            normalizedPhoto,
            @"^data:(?<contentType>[\w!#$&^_.+-]+\/[\w!#$&^_.+-]+);base64,(?<payload>.+)$",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            throw new InvalidOperationException("Invalid barber photo format.");
        }

        barber.PhotoContentType = match.Groups["contentType"].Value;
        barber.PhotoBytes = Convert.FromBase64String(match.Groups["payload"].Value);
    }

    private static string? BuildPhotoDataUrl(BarberProfile barber)
    {
        if (barber.PhotoBytes is null || barber.PhotoBytes.Length == 0 || string.IsNullOrWhiteSpace(barber.PhotoContentType))
        {
            return null;
        }

        return $"data:{barber.PhotoContentType};base64,{Convert.ToBase64String(barber.PhotoBytes)}";
    }

    private static TimeBlockDto MapTimeBlock(TimeBlock entity)
    {
        return new TimeBlockDto(
            entity.Id,
            entity.BarberId,
            entity.StartsAtUtc,
            entity.EndsAtUtc,
            entity.Reason,
            entity.IsAllDay,
            entity.Type);
    }
}
