using Barbershop.Application.Contracts;
using Barbershop.Application.DTOs.Catalog;
using Barbershop.Application.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Barbershop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class CombosController : ControllerBase
{
    private readonly ICatalogService _catalogService;

    public CombosController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(PagedResult<ComboDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ComboDto>>> Get(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        [FromQuery] bool? activeOnly = null,
        CancellationToken cancellationToken = default)
    {
        var response = await _catalogService.GetCombosAsync(new PagedQuery(page, pageSize, search, activeOnly), cancellationToken);
        return Ok(response);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ComboDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ComboDto>> Create([FromBody] ComboUpsertRequest request, CancellationToken cancellationToken)
    {
        var response = await _catalogService.CreateComboAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(ComboDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ComboDto>> Update(Guid id, [FromBody] ComboUpsertRequest request, CancellationToken cancellationToken)
    {
        var response = await _catalogService.UpdateComboAsync(id, request, cancellationToken);
        return Ok(response);
    }
}
