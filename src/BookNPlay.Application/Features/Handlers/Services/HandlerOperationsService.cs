using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;

namespace BookNPlay.Application.Features.Handlers.Services;

public sealed class HandlerOperationsService : IHandlerOperationsService
{
    private readonly IHandlerOperationsRepository _repository;
    private readonly IHandlerService _handlerService;

    public HandlerOperationsService(IHandlerOperationsRepository repository, IHandlerService handlerService)
    {
        _repository = repository;
        _handlerService = handlerService;
    }

    public async Task<BlockedSlotResponse> BlockSlotAsync(BlockSlotRequest request, CancellationToken cancellationToken = default)
    {
        await _handlerService.EnsureCanPerformAsync(request.ArenaId, request.HandlerUserId, "BLOCK_SLOT", cancellationToken);

        var courtBelongs = await _repository.CourtBelongsToArenaAsync(request.ArenaId, request.CourtId, cancellationToken);
        if (!courtBelongs)
        {
            throw new ValidationException("Court does not belong to the selected arena.");
        }

        if (request.EndAt <= request.StartAt)
        {
            throw new ValidationException("EndAt must be after StartAt.");
        }

        var hasOverlap = await _repository.HasBlockedOverlapAsync(request.CourtId, request.StartAt, request.EndAt, cancellationToken);
        if (hasOverlap)
        {
            throw new ConflictException("Selected time overlaps with an existing blocked slot.");
        }

        // Reason stores type + note for now (no schema change needed).
        var type = request.BlockType.Trim();
        var reason = $"[{type}] {request.Reason.Trim()}";

        var id = await _repository.CreateBlockedSlotAsync(request.CourtId, request.HandlerUserId, request.StartAt, request.EndAt, reason, cancellationToken);

        return new BlockedSlotResponse(
            id,
            request.CourtId,
            request.ArenaId,
            request.StartAt,
            request.EndAt,
            reason,
            type,
            request.HandlerUserId,
            DateTimeOffset.UtcNow);
    }

    public async Task<IReadOnlyList<BlockedSlotResponse>> GetBlockedSlotsAsync(long arenaId, DateOnly date, Guid handlerUserId, CancellationToken cancellationToken = default)
    {
        // Any active handler in arena can view dashboard/blocked slots (must be assigned).
        await EnsureAssignedToArenaAsync(arenaId, handlerUserId, cancellationToken);
        return await _repository.GetBlockedSlotsAsync(arenaId, date, cancellationToken);
    }

    public async Task<HandlerDashboardResponse> GetDashboardAsync(long arenaId, DateOnly date, Guid handlerUserId, CancellationToken cancellationToken = default)
    {
        await EnsureAssignedToArenaAsync(arenaId, handlerUserId, cancellationToken);

        var todayBookings = await _repository.GetTodayBookingsCountAsync(arenaId, date, cancellationToken);
        var blockedSlots = await _repository.GetBlockedSlotsCountAsync(arenaId, date, cancellationToken);
        var activeHandlers = await _repository.GetActiveHandlersCountAsync(arenaId, cancellationToken);

        return new HandlerDashboardResponse(arenaId, date, todayBookings, blockedSlots, activeHandlers);
    }

    public async Task<OfflineBookingResponse> CreateOfflineBookingAsync(CreateOfflineBookingRequest request, CancellationToken cancellationToken = default)
    {
        await _handlerService.EnsureCanPerformAsync(request.ArenaId, request.HandlerUserId, "WALK_IN_BOOKING", cancellationToken);

        var courtBelongs = await _repository.CourtBelongsToArenaAsync(request.ArenaId, request.CourtId, cancellationToken);
        if (!courtBelongs)
        {
            throw new ValidationException("Court does not belong to the selected arena.");
        }

        if (request.EndAt <= request.StartAt)
        {
            throw new ValidationException("EndAt must be after StartAt.");
        }

        if (await _repository.HasBlockedOverlapAsync(request.CourtId, request.StartAt, request.EndAt, cancellationToken))
        {
            throw new ConflictException("Selected time overlaps with a blocked slot.");
        }

        if (await _repository.HasBookingConflictAsync(request.CourtId, request.StartAt, request.EndAt, cancellationToken))
        {
            throw new ConflictException("Selected time overlaps with an existing booking.");
        }

        var reference = $"WALKIN-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        try
        {
            return await _repository.CreateOfflineBookingAsync(request, reference, cancellationToken);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("overlaps", StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("Selected time overlaps with an existing booking.");
        }
    }

    private async Task EnsureAssignedToArenaAsync(long arenaId, Guid handlerUserId, CancellationToken cancellationToken)
    {
        // Reuse permission check by verifying assignment through a direct call pattern.
        // We use CHECK_IN as a harmless probe? No. Instead do a dedicated check by trying to fetch assignments.
        // Simpler: require at least one known permission by checking active assignment through BLOCK_SLOT/WALK_IN_BOOKING/CHECK_IN/CASH_COLLECTION is not right.
        // So we do a lightweight check using repository through service by attempting dashboard-specific rule:
        // if handler has any active assignment in arena, allow.
        // We'll implement by calling EnsureCanPerformAsync with a soft approach is not possible.
        // Therefore use a direct repo query via GetByArenaId + in-memory check.
        var assignments = await _handlerService.GetByArenaIdAsync(arenaId, cancellationToken);
        var hasActive = assignments.Any(a => a.HandlerUserId == handlerUserId && a.Status.Equals("Active", StringComparison.OrdinalIgnoreCase));
        if (!hasActive)
        {
            throw new ForbiddenException("Handler is not actively assigned to this arena.");
        }
    }
}
