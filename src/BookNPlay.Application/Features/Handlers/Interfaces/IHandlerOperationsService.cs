using BookNPlay.Application.Features.Handlers.DTOs;

namespace BookNPlay.Application.Features.Handlers.Interfaces;

public interface IHandlerOperationsService
{
    Task<BlockedSlotResponse> BlockSlotAsync(BlockSlotRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BlockedSlotResponse>> GetBlockedSlotsAsync(long arenaId, DateOnly date, Guid handlerUserId, CancellationToken cancellationToken = default);
    Task<HandlerDashboardResponse> GetDashboardAsync(long arenaId, DateOnly date, Guid handlerUserId, CancellationToken cancellationToken = default);
    Task<OfflineBookingResponse> CreateOfflineBookingAsync(CreateOfflineBookingRequest request, CancellationToken cancellationToken = default);
}
