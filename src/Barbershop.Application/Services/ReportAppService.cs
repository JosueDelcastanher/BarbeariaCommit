using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Reports;
using Barbershop.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Barbershop.Application.Services;

public sealed class ReportAppService : IReportService
{
    private readonly IApplicationDbContext _dbContext;
    private readonly IClockService _clockService;

    public ReportAppService(IApplicationDbContext dbContext, IClockService clockService)
    {
        _dbContext = dbContext;
        _clockService = clockService;
    }

    public async Task<DashboardReportDto> GetDashboardAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (to < from)
        {
            throw new InvalidOperationException("The end date must be greater than or equal to the start date.");
        }

        var fromUtc = _clockService.ConvertToUtc(from.ToDateTime(TimeOnly.MinValue));
        var toUtc = _clockService.ConvertToUtc(to.ToDateTime(TimeOnly.MinValue).AddDays(1));

        var appointments = await _dbContext.Appointments
            .AsNoTracking()
            .Include(x => x.Barber)
            .Where(x => x.StartsAtUtc >= fromUtc && x.StartsAtUtc < toUtc)
            .ToListAsync(cancellationToken);

        var estimatedRevenue = appointments
            .Where(x => x.Status is AppointmentStatus.Confirmed or AppointmentStatus.Finalized)
            .Sum(x => x.NetPrice);

        var statusBreakdown = appointments
            .GroupBy(x => x.Status)
            .Select(group => new StatusSummaryDto(group.Key, group.Count()))
            .OrderBy(x => x.Status)
            .ToList();

        var topBarbers = appointments
            .Where(x => x.Barber is not null)
            .GroupBy(x => new { x.BarberId, x.Barber!.DisplayName })
            .Select(group => new BarberRankingDto(
                group.Key.BarberId,
                group.Key.DisplayName,
                group.Count(),
                group.Where(x => x.Status is AppointmentStatus.Confirmed or AppointmentStatus.Finalized)
                    .Sum(x => x.NetPrice)))
            .OrderByDescending(x => x.Revenue)
            .ThenBy(x => x.BarberName)
            .Take(5)
            .ToList();

        return new DashboardReportDto(
            appointments.Count,
            decimal.Round(estimatedRevenue, 2),
            statusBreakdown,
            topBarbers);
    }
}
