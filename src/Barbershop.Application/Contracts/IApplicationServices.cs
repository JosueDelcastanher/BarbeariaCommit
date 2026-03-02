using Barbershop.Application.DTOs.Appointments;
using Barbershop.Application.DTOs.Auth;
using Barbershop.Application.DTOs.Barbers;
using Barbershop.Application.DTOs.Catalog;
using Barbershop.Application.DTOs.Common;
using Barbershop.Application.DTOs.Reports;
using Barbershop.Application.DTOs.Schedule;

namespace Barbershop.Application.Contracts;

public interface IAuthService
{
    Task<AuthResponse> RegisterCustomerAsync(RegisterCustomerRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken cancellationToken = default);
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);
}

public interface ICatalogService
{
    Task<PagedResult<ServiceDto>> GetServicesAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<ServiceDto> CreateServiceAsync(ServiceUpsertRequest request, CancellationToken cancellationToken = default);
    Task<ServiceDto> UpdateServiceAsync(Guid id, ServiceUpsertRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<ComboDto>> GetCombosAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<ComboDto> CreateComboAsync(ComboUpsertRequest request, CancellationToken cancellationToken = default);
    Task<ComboDto> UpdateComboAsync(Guid id, ComboUpsertRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<CouponDto>> GetCouponsAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<CouponDto> CreateCouponAsync(CouponUpsertRequest request, CancellationToken cancellationToken = default);
}

public interface IBarberService
{
    Task<PagedResult<BarberDto>> GetBarbersAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<BarberDto> CreateBarberAsync(CreateBarberRequest request, CancellationToken cancellationToken = default);
    Task<BarberDto> UpdateBarberAsync(Guid id, UpdateBarberRequest request, CancellationToken cancellationToken = default);
    Task<ScheduleConfigDto> UpsertScheduleConfigAsync(ScheduleConfigRequest request, CancellationToken cancellationToken = default);
    Task<TimeBlockDto> CreateTimeBlockAsync(TimeBlockRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<TimeBlockDto>> GetTimeBlocksAsync(Guid? barberId, DateOnly? date, PagedQuery query, CancellationToken cancellationToken = default);
}

public interface IAppointmentService
{
    Task<IReadOnlyCollection<AvailabilitySlotDto>> GetAvailabilityAsync(AvailabilityRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> CreateAppointmentAsync(AppointmentCreateRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> RescheduleAppointmentAsync(Guid appointmentId, AppointmentRescheduleRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> ChangeStatusAsync(Guid appointmentId, AppointmentStatusChangeRequest request, CancellationToken cancellationToken = default);
    Task<AppointmentDto> UpdatePaymentStatusAsync(Guid appointmentId, PaymentStatusUpdateRequest request, CancellationToken cancellationToken = default);
    Task<PagedResult<AppointmentDto>> GetAppointmentsAsync(AppointmentQuery query, CancellationToken cancellationToken = default);
    Task<WaitlistDto> AddToWaitlistAsync(WaitlistCreateRequest request, CancellationToken cancellationToken = default);
    Task<ReviewDto> CreateReviewAsync(Guid appointmentId, Guid customerUserId, ReviewCreateRequest request, CancellationToken cancellationToken = default);
}

public interface IReportService
{
    Task<DashboardReportDto> GetDashboardAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken = default);
}
