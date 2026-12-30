using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BookNPlay.API.Features.Handlers;

[ApiController]
[Route("api/handlers")]
public sealed class HandlerOperationsController : ControllerBase
{
    private readonly IHandlerOperationsService _operationsService;

    public HandlerOperationsController(IHandlerOperationsService operationsService)
    {
        _operationsService = operationsService;
    }

    [HttpPost("slots/block")]
    public async Task<IActionResult> BlockSlot([FromBody] BlockSlotRequest request, CancellationToken cancellationToken)
    {
        var result = await _operationsService.BlockSlotAsync(request, cancellationToken);
        return Ok(result);
    }

    [HttpGet("slots/blocked")]
    public async Task<IActionResult> GetBlockedSlots([FromQuery] long arenaId, [FromQuery] DateOnly date, [FromQuery] Guid handlerUserId, CancellationToken cancellationToken)
    {
        var result = await _operationsService.GetBlockedSlotsAsync(arenaId, date, handlerUserId, cancellationToken);
        return Ok(result);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard([FromQuery] long arenaId, [FromQuery] DateOnly date, [FromQuery] Guid handlerUserId, CancellationToken cancellationToken)
    {
        var result = await _operationsService.GetDashboardAsync(arenaId, date, handlerUserId, cancellationToken);
        return Ok(result);
    }

    [HttpPost("bookings/offline")]
    public async Task<IActionResult> CreateOfflineBooking([FromBody] CreateOfflineBookingRequest request, CancellationToken cancellationToken)
    {
        var result = await _operationsService.CreateOfflineBookingAsync(request, cancellationToken);
        return Ok(result);
    }
}
