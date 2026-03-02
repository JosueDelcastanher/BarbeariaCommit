using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Catalog;
using Barbershop.Application.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CouponsController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public CouponsController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(PagedResult<CouponDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CouponDto>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var response = await _catalogService.GetCouponsAsync(new PagedQuery(page, pageSize, search, activeOnly), cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(CouponDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<CouponDto>> Create([FromBody] CouponUpsertRequest request, CancellationToken cancellationToken)
    {
        var response = await _catalogService.CreateCouponAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }
}
