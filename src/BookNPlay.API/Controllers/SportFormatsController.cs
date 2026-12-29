using BookNPlay.API.Common;
using BookNPlay.Application.Features.SportFormats.DTOs;
using BookNPlay.Application.Features.SportFormats.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Features.SportFormats.Controllers;

[ApiController]
[Route("api/sport-formats")]
[Produces("application/json")]
public sealed class SportFormatsController : ControllerBase
{
    private const string AdminRole = "SUPER_ADMIN";

    private readonly ISportFormatService _service;

    public SportFormatsController(ISportFormatService service)
    {
        _service = service;
    }

    /// <summary>Lists formats. sportId=0 (default) returns formats of all sports.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SportFormatResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(
        [FromQuery] long sportId = 0,
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
        => Ok(await _service.GetAllAsync(sportId, includeInactive, cancellationToken));

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(SportFormatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
        => (await _service.GetByIdAsync(id, cancellationToken)).ToActionResult(this);

    [HttpPost]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType(typeof(SportFormatResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateSportFormatRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(request, User.GetUserId(), cancellationToken);
        return result.ToActionResult(this, created =>
            CreatedAtAction(nameof(GetById), new { id = created.Id }, created));
    }

    [HttpPut("{id:long}")]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType(typeof(SportFormatResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateSportFormatRequest request, CancellationToken cancellationToken)
        => (await _service.UpdateAsync(id, request, User.GetUserId(), cancellationToken)).ToActionResult(this);

    /// <summary>Soft-deletes (deactivates) a format.</summary>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
        => (await _service.DeleteAsync(id, User.GetUserId(), cancellationToken)).ToActionResult(this, _ => NoContent());
}