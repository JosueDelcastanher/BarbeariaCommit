using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Schedule;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AvailabilityController : ControllerBase
{
    private readonly IAppointmentService _appointmentService;

    public AvailabilityController(IAppointmentService appointmentService)
    {
        _appointmentService = appointmentService;
    }

    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(IReadOnlyCollection<AvailabilitySlotDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<AvailabilitySlotDto>>> Get(
        [FromQuery] DateOnly date,
        [FromQuery] Guid? barberId,
        [FromQuery] Guid? serviceId,
        [FromQuery] Guid? comboId,
        CancellationToken cancellationToken)
    {
        var response = await _appointmentService.GetAvailabilityAsync(
            new AvailabilityRequest(date, barberId, serviceId, comboId),
            cancellationToken);

        return Ok(response);
    }
}
