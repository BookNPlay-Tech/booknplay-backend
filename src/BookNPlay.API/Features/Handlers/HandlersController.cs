using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Features.Handlers;

[ApiController]
[Route("api/[controller]")]
public sealed class HandlersController : ControllerBase
{
    private readonly IHandlerService _handlerService;

    public HandlersController(IHandlerService handlerService)
    {
        _handlerService = handlerService;
    }

    [HttpPost("invite")]
    public async Task<IActionResult> Invite([FromBody] InviteHandlerRequest request, CancellationToken cancellationToken)
    {
        var result = await _handlerService.InviteAsync(request, request.InvitedBy, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById([FromRoute] long id, CancellationToken cancellationToken)
    {
        var result = await _handlerService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetByArenaId([FromQuery] long arenaId, CancellationToken cancellationToken)
    {
        var result = await _handlerService.GetByArenaIdAsync(arenaId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("permissions")]
    public async Task<IActionResult> GetPermissions(CancellationToken cancellationToken)
    {
        var result = await _handlerService.GetPermissionsAsync(cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id:long}/permissions")]
    public async Task<IActionResult> UpdatePermissions([FromRoute] long id, [FromBody] UpdateHandlerPermissionsRequest request, CancellationToken cancellationToken)
    {
        var result = await _handlerService.UpdatePermissionsAsync(id, request, request.GrantedBy, cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id:long}/status")]
    public async Task<IActionResult> UpdateStatus([FromRoute] long id, [FromBody] UpdateHandlerStatusRequest request, CancellationToken cancellationToken)
    {
        var result = await _handlerService.UpdateStatusAsync(id, request, cancellationToken);
        return Ok(result);
    }
}
