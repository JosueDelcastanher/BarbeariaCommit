using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Catalog;
using Barbershop.Application.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ServicesController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public ServicesController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ServiceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ServiceDto>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var response = await _catalogService.GetServicesAsync(new PagedQuery(page, pageSize, search, activeOnly), cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ServiceDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ServiceDto>> Create([FromBody] ServiceUpsertRequest request, CancellationToken cancellationToken)
    {
        var response = await _catalogService.CreateServiceAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ServiceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ServiceDto>> Update(Guid id, [FromBody] ServiceUpsertRequest request, CancellationToken cancellationToken)
    {
        var response = await _catalogService.UpdateServiceAsync(id, request, cancellationToken);
        return Ok(response);
    }
}
