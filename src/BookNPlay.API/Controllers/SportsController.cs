using BookNPlay.API.Common;
using BookNPlay.Application.Features.Sports.DTOs;
using BookNPlay.Application.Features.Sports.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Features.Sports.Controllers;

[ApiController]
[Route("api/sports")]
[Produces("application/json")]
public sealed class SportsController : ControllerBase
{
    private const string AdminRole = "SUPER_ADMIN";

    private readonly ISportService _service;

    public SportsController(ISportService service)
    {
        _service = service;
    }

    /// <summary>Lists sports ordered by position. Inactive ones only when includeInactive=true.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<SportResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false, CancellationToken cancellationToken = default)
        => Ok(await _service.GetAllAsync(includeInactive, cancellationToken));

    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(SportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
        => (await _service.GetByIdAsync(id, cancellationToken)).ToActionResult(this);

    /// <summary>Creates a sport (SUPER_ADMIN).</summary>
    [HttpPost]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType(typeof(SportResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateSportRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(request, User.GetUserId(), cancellationToken);
        return result.ToActionResult(this, created =>
            CreatedAtAction(nameof(GetById), new { id = created.Id }, created));
    }

    /// <summary>Updates a sport (SUPER_ADMIN).</summary>
    [HttpPut("{id:long}")]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType(typeof(SportResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(long id, [FromBody] UpdateSportRequest request, CancellationToken cancellationToken)
        => (await _service.UpdateAsync(id, request, User.GetUserId(), cancellationToken)).ToActionResult(this);

    /// <summary>Soft-deletes a sport. Blocked while it has active formats (SUPER_ADMIN).</summary>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = AdminRole)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
        => (await _service.DeleteAsync(id, User.GetUserId(), cancellationToken)).ToActionResult(this, _ => NoContent());
}