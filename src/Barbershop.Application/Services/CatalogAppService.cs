using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Catalog;
using Barbershop.Application.DTOs.Common;
using Barbershop.Domain.Enums;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using CatalogEntity = Barbershop.Domain.Entities.CatalogService;
using ComboEntity = Barbershop.Domain.Entities.Combo;
using ComboItemEntity = Barbershop.Domain.Entities.ComboItem;
using CouponEntity = Barbershop.Domain.Entities.Coupon;

namespace Barbershop.Application.Services;

public sealed class CatalogAppService : ICatalogService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IClockService _clockService;
    private readonly IValidator<ServiceUpsertRequest> _serviceValidator;
    private readonly IValidator<ComboUpsertRequest> _comboValidator;
    private readonly IValidator<CouponUpsertRequest> _couponValidator;

    public CatalogAppService(
        IApplicationDbContext dbContext,
        IClockService clockService,
        IValidator<ServiceUpsertRequest> serviceValidator,
        IValidator<ComboUpsertRequest> comboValidator,
        IValidator<CouponUpsertRequest> couponValidator)
    {
        _dbContext = dbContext;
        _clockService = clockService;
        _serviceValidator = serviceValidator;
        _comboValidator = comboValidator;
        _couponValidator = couponValidator;
    }

    public async Task<PagedResult<ServiceDto>> GetServicesAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Services.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(x =>
                x.Name.ToLower().Contains(search) ||
                x.Description.ToLower().Contains(search));
        }

        if (query.ActiveOnly.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.IsActive == query.ActiveOnly.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var items = await baseQuery
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new ServiceDto(x.Id, x.Name, x.Description, x.Price, x.DurationMinutes, x.IsActive))
            .ToListAsync(cancellationToken);

        return new PagedResult<ServiceDto>(items, page, pageSize, totalCount);
    }

    public async Task<ServiceDto> CreateServiceAsync(ServiceUpsertRequest request, CancellationToken cancellationToken = default)
    {
        await _serviceValidator.ValidateAndThrowAsync(request, cancellationToken);

        var entity = new CatalogEntity
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            Price = request.Price,
            DurationMinutes = request.DurationMinutes,
            IsActive = request.IsActive
        };

        _dbContext.Services.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapService(entity);
    }

    public async Task<ServiceDto> UpdateServiceAsync(Guid id, ServiceUpsertRequest request, CancellationToken cancellationToken = default)
    {
        await _serviceValidator.ValidateAndThrowAsync(request, cancellationToken);

        var entity = await _dbContext.Services.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            throw new KeyNotFoundException("Service not found.");
        }

        entity.Name = request.Name.Trim();
        entity.Description = request.Description.Trim();
        entity.Price = request.Price;
        entity.DurationMinutes = request.DurationMinutes;
        entity.IsActive = request.IsActive;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapService(entity);
    }

    public async Task<PagedResult<ComboDto>> GetCombosAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Combos
            .AsNoTracking()
            .Include(x => x.Items)
                .ThenInclude(x => x.Service)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(x =>
                x.Name.ToLower().Contains(search) ||
                x.Description.ToLower().Contains(search));
        }

        if (query.ActiveOnly.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.IsActive == query.ActiveOnly.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var items = await baseQuery
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ComboDto>(items.Select(MapCombo).ToList(), page, pageSize, totalCount);
    }

    public async Task<ComboDto> CreateComboAsync(ComboUpsertRequest request, CancellationToken cancellationToken = default)
    {
        await _comboValidator.ValidateAndThrowAsync(request, cancellationToken);

        var serviceIds = request.Items.Select(x => x.ServiceId).Distinct().ToList();
        var services = await _dbContext.Services
            .Where(x => serviceIds.Contains(x.Id) && x.IsActive)
            .ToListAsync(cancellationToken);

        if (services.Count != serviceIds.Count)
        {
            throw new InvalidOperationException("All combo services must exist and be active.");
        }

        var entity = BuildComboEntity(request, services);
        _dbContext.Combos.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        entity = await _dbContext.Combos
            .AsNoTracking()
            .Include(x => x.Items)
                .ThenInclude(x => x.Service)
            .SingleAsync(x => x.Id == entity.Id, cancellationToken);

        return MapCombo(entity);
    }

    public async Task<ComboDto> UpdateComboAsync(Guid id, ComboUpsertRequest request, CancellationToken cancellationToken = default)
    {
        await _comboValidator.ValidateAndThrowAsync(request, cancellationToken);

        var entity = await _dbContext.Combos
            .Include(x => x.Items)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (entity is null)
        {
            throw new KeyNotFoundException("Combo not found.");
        }

        var serviceIds = request.Items.Select(x => x.ServiceId).Distinct().ToList();
        var services = await _dbContext.Services
            .Where(x => serviceIds.Contains(x.Id) && x.IsActive)
            .ToListAsync(cancellationToken);

        if (services.Count != serviceIds.Count)
        {
            throw new InvalidOperationException("All combo services must exist and be active.");
        }

        _dbContext.ComboItems.RemoveRange(entity.Items);

        entity.Name = request.Name.Trim();
        entity.Description = request.Description.Trim();
        entity.DiscountType = request.DiscountType;
        entity.DiscountValue = request.DiscountValue;
        entity.IsActive = request.IsActive;
        entity.Items = request.Items.Select(item => new ComboItemEntity
        {
            ComboId = entity.Id,
            ServiceId = item.ServiceId,
            Quantity = item.Quantity
        }).ToList();

        var (finalPrice, totalDuration) = CalculateComboTotals(request, services);
        entity.FinalPrice = finalPrice;
        entity.TotalDurationMinutes = totalDuration;
        entity.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);

        entity = await _dbContext.Combos
            .AsNoTracking()
            .Include(x => x.Items)
                .ThenInclude(x => x.Service)
            .SingleAsync(x => x.Id == id, cancellationToken);

        return MapCombo(entity);
    }

    public async Task<PagedResult<CouponDto>> GetCouponsAsync(PagedQuery query, CancellationToken cancellationToken = default)
    {
        var baseQuery = _dbContext.Coupons.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(x =>
                x.Code.ToLower().Contains(search) ||
                x.Description.ToLower().Contains(search));
        }

        if (query.ActiveOnly.HasValue)
        {
            baseQuery = baseQuery.Where(x => x.IsActive == query.ActiveOnly.Value);
        }

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 20 : query.PageSize;

        var items = await baseQuery
            .OrderByDescending(x => x.StartsAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => MapCoupon(x))
            .ToListAsync(cancellationToken);

        return new PagedResult<CouponDto>(items, page, pageSize, totalCount);
    }

    public async Task<CouponDto> CreateCouponAsync(CouponUpsertRequest request, CancellationToken cancellationToken = default)
    {
        await _couponValidator.ValidateAndThrowAsync(request, cancellationToken);

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var codeExists = await _dbContext.Coupons.AnyAsync(x => x.Code == normalizedCode, cancellationToken);
        if (codeExists)
        {
            throw new InvalidOperationException("Coupon code already exists.");
        }

        var entity = new CouponEntity
        {
            Code = normalizedCode,
            Description = request.Description.Trim(),
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            MinimumOrderValue = request.MinimumOrderValue,
            MaxUsages = request.MaxUsages,
            StartsAtUtc = _clockService.ConvertToUtc(request.StartsAtLocal),
            EndsAtUtc = _clockService.ConvertToUtc(request.EndsAtLocal),
            IsActive = request.IsActive
        };

        _dbContext.Coupons.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return MapCoupon(entity);
    }

    private static ServiceDto MapService(CatalogEntity entity)
    {
        return new ServiceDto(entity.Id, entity.Name, entity.Description, entity.Price, entity.DurationMinutes, entity.IsActive);
    }

    private static ComboDto MapCombo(ComboEntity entity)
    {
        var items = entity.Items
            .OrderBy(x => x.Service!.Name)
            .Select(x => new ComboItemDto(x.ServiceId, x.Service?.Name ?? string.Empty, x.Quantity))
            .ToList();

        return new ComboDto(
            entity.Id,
            entity.Name,
            entity.Description,
            entity.DiscountType,
            entity.DiscountValue,
            entity.FinalPrice,
            entity.TotalDurationMinutes,
            entity.IsActive,
            items);
    }

    private static CouponDto MapCoupon(CouponEntity entity)
    {
        return new CouponDto(
            entity.Id,
            entity.Code,
            entity.Description,
            entity.DiscountType,
            entity.DiscountValue,
            entity.MinimumOrderValue,
            entity.MaxUsages,
            entity.CurrentUsages,
            entity.StartsAtUtc,
            entity.EndsAtUtc,
            entity.IsActive);
    }

    private static ComboEntity BuildComboEntity(ComboUpsertRequest request, IReadOnlyCollection<CatalogEntity> services)
    {
        var (finalPrice, totalDuration) = CalculateComboTotals(request, services);

        return new ComboEntity
        {
            Name = request.Name.Trim(),
            Description = request.Description.Trim(),
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            FinalPrice = finalPrice,
            TotalDurationMinutes = totalDuration,
            IsActive = request.IsActive,
            Items = request.Items.Select(item => new ComboItemEntity
            {
                ServiceId = item.ServiceId,
                Quantity = item.Quantity
            }).ToList()
        };
    }

    private static (decimal FinalPrice, int TotalDurationMinutes) CalculateComboTotals(
        ComboUpsertRequest request,
        IReadOnlyCollection<CatalogEntity> services)
    {
        decimal gross = 0;
        var duration = 0;

        foreach (var item in request.Items)
        {
            var service = services.Single(x => x.Id == item.ServiceId);
            gross += service.Price * item.Quantity;
            duration += service.DurationMinutes * item.Quantity;
        }

        var discount = request.DiscountType switch
        {
            DiscountType.Percentage => gross * (request.DiscountValue / 100m),
            DiscountType.FixedAmount => request.DiscountValue,
            _ => 0m
        };

        var finalPrice = gross - discount;
        if (finalPrice < 0)
        {
            finalPrice = 0;
        }

        return (decimal.Round(finalPrice, 2), duration);
    }
}
