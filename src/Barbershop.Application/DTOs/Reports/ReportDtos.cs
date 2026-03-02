using Barbershop.Domain.Enums;

namespace Barbershop.Application.DTOs.Reports;

public sealed record StatusSummaryDto(AppointmentStatus Status, int Count);

public sealed record BarberRankingDto(Guid BarberId, string BarberName, int TotalAppointments, decimal Revenue);

public sealed record DashboardReportDto(
    int TotalAppointments,
    decimal EstimatedRevenue,
    IReadOnlyCollection<StatusSummaryDto> StatusBreakdown,
    IReadOnlyCollection<BarberRankingDto> TopBarbers);
