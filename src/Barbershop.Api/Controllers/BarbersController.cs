using Barbershop.Api.Infrastructure;
using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Barbers;
using Barbershop.Application.DTOs.Common;
using Barbershop.Application.DTOs.Schedule;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class BarbersController : ControllerBase
{
    private readonly IBarberService _barberService;

    public BarbersController(IBarberService barberService)
    {
        _barberService = barberService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<BarberDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BarberDto>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var response = await _barberService.GetBarbersAsync(new PagedQuery(page, pageSize, search, activeOnly), cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(BarberDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<BarberDto>> Create([FromBody] CreateBarberRequest request, CancellationToken cancellationToken)
    {
        var response = await _barberService.CreateBarberAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = response.BarberId }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(BarberDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BarberDto>> Update(Guid id, [FromBody] UpdateBarberRequest request, CancellationToken cancellationToken)
    {
        var response = await _barberService.UpdateBarberAsync(id, request, cancellationToken);
        return Ok(response);
    }

    [HttpPost("schedule")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ScheduleConfigDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ScheduleConfigDto>> UpsertSchedule([FromBody] ScheduleConfigRequest request, CancellationToken cancellationToken)
    {
        var response = await _barberService.UpsertScheduleConfigAsync(request, cancellationToken);
        return Ok(response);
    }

    [HttpGet("blocks")]
    [Authorize(Roles = "Admin,Barber")]
    [ProducesResponseType(typeof(PagedResult<TimeBlockDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<TimeBlockDto>>> GetBlocks(
        [FromQuery] Guid? barberId = null,
        [FromQuery] DateOnly? date = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (User.IsInRole("Barber") && !User.IsInRole("Admin"))
        {
            barberId = User.GetOptionalGuidClaim("barber_id");
        }

        var response = await _barberService.GetTimeBlocksAsync(barberId, date, new PagedQuery(page, pageSize), cancellationToken);
        return Ok(response);
    }

    [HttpPost("blocks")]
    [Authorize(Roles = "Admin,Barber")]
    [ProducesResponseType(typeof(TimeBlockDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<TimeBlockDto>> CreateBlock([FromBody] TimeBlockRequest request, CancellationToken cancellationToken)
    {
        var finalRequest = request;

        if (User.IsInRole("Barber") && !User.IsInRole("Admin"))
        {
            var barberId = User.GetOptionalGuidClaim("barber_id")
                ?? throw new UnauthorizedAccessException("Barber identity is missing from the token.");

            finalRequest = request with { BarberId = barberId };
        }

        var response = await _barberService.CreateTimeBlockAsync(finalRequest, cancellationToken);
        return CreatedAtAction(nameof(GetBlocks), new { id = response.Id }, response);
    }
}
