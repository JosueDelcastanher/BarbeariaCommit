using Barbershop.Api.Infrastructure;
using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Appointments;
using Barbershop.Application.DTOs.Common;
using Barbershop.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AppointmentsController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AppointmentsController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(PagedResult<AppointmentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AppointmentDto>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] Guid? barberId = null,
        [FromQuery] DateOnly? date = null,
        [FromQuery] AppointmentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var requestUserId = User.GetRequiredUserId();
        Guid? queryUserId = User.IsInRole("Admin") ? null : requestUserId;

        var response = await _appointmentService.GetAppointmentsAsync(
            new AppointmentQuery(page, pageSize, queryUserId, barberId, date, status),
            cancellationToken);

        return Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = "Customer,Admin")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<AppointmentDto>> Create([FromBody] CreateAppointmentBody request, CancellationToken cancellationToken)
    {
        var response = await _appointmentService.CreateAppointmentAsync(
            new AppointmentCreateRequest(
                User.GetRequiredUserId(),
                request.BarberId,
                request.Date,
                request.StartTime,
                request.ServiceId,
                request.ComboId,
                request.CouponCode,
                request.Notes,
                request.AddToWaitlistIfUnavailable),
            cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}/reschedule")]
    [Authorize(Roles = "Customer,Barber,Admin")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentDto>> Reschedule(Guid id, [FromBody] RescheduleAppointmentBody request, CancellationToken cancellationToken)
    {
        var response = await _appointmentService.RescheduleAppointmentAsync(
            id,
            new AppointmentRescheduleRequest(
                User.GetRequiredUserId(),
                request.Date,
                request.StartTime,
                request.BarberId),
            cancellationToken);

        return Ok(response);
    }

    [HttpPut("{id:guid}/status")]
    [Authorize(Roles = "Customer,Barber,Admin")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentDto>> ChangeStatus(Guid id, [FromBody] ChangeAppointmentStatusBody request, CancellationToken cancellationToken)
    {
        var response = await _appointmentService.ChangeStatusAsync(
            id,
            new AppointmentStatusChangeRequest(User.GetRequiredUserId(), request.Status, request.Reason),
            cancellationToken);

        return Ok(response);
    }

    [HttpPut("{id:guid}/payment")]
    [Authorize(Roles = "Barber,Admin")]
    [ProducesResponseType(typeof(AppointmentDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AppointmentDto>> UpdatePayment(Guid id, [FromBody] UpdatePaymentBody request, CancellationToken cancellationToken)
    {
        var response = await _appointmentService.UpdatePaymentStatusAsync(
            id,
            new PaymentStatusUpdateRequest(User.GetRequiredUserId(), request.PaymentStatus),
            cancellationToken);

        return Ok(response);
    }

    [HttpPost("waitlist")]
    [Authorize(Roles = "Customer,Admin")]
    [ProducesResponseType(typeof(WaitlistDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<WaitlistDto>> AddToWaitlist([FromBody] CreateWaitlistBody request, CancellationToken cancellationToken)
    {
        var response = await _appointmentService.AddToWaitlistAsync(
            new WaitlistCreateRequest(
                User.GetRequiredUserId(),
                request.PreferredBarberId,
                request.ServiceId,
                request.ComboId,
                request.PreferredDate),
            cancellationToken);

        return CreatedAtAction(nameof(AddToWaitlist), new { id = response.Id }, response);
    }

    [HttpPost("{id:guid}/reviews")]
    [Authorize(Roles = "Customer")]
    [ProducesResponseType(typeof(ReviewDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReviewDto>> CreateReview(Guid id, [FromBody] CreateReviewBody request, CancellationToken cancellationToken)
    {
        var response = await _appointmentService.CreateReviewAsync(
            id,
            User.GetRequiredUserId(),
            new ReviewCreateRequest(request.Rating, request.Comment),
            cancellationToken);

        return CreatedAtAction(nameof(CreateReview), new { id = response.Id }, response);
    }

    public sealed record CreateAppointmentBody(
        Guid? BarberId,
        DateOnly Date,
        TimeOnly StartTime,
        Guid? ServiceId,
        Guid? ComboId,
        string? CouponCode,
        string? Notes,
        bool AddToWaitlistIfUnavailable);

    public sealed record RescheduleAppointmentBody(DateOnly Date, TimeOnly StartTime, Guid? BarberId);

    public sealed record ChangeAppointmentStatusBody(AppointmentStatus Status, string? Reason);

    public sealed record UpdatePaymentBody(PaymentStatus PaymentStatus);

    public sealed record CreateWaitlistBody(Guid? PreferredBarberId, Guid? ServiceId, Guid? ComboId, DateOnly PreferredDate);

    public sealed record CreateReviewBody(int Rating, string Comment);
}
