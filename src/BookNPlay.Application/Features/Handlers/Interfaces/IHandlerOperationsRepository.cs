using BookNPlay.Application.Features.Handlers.DTOs;

namespace BookNPlay.Application.Features.Handlers.Interfaces;

public interface IHandlerOperationsRepository
{
    Task<long> CreateBlockedSlotAsync(long courtId, Guid createdBy, DateTimeOffset startAt, DateTimeOffset endAt, string reason, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BlockedSlotResponse>> GetBlockedSlotsAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default);
    Task<bool> CourtBelongsToArenaAsync(long arenaId, long courtId, CancellationToken cancellationToken = default);
    Task<bool> HasBlockedOverlapAsync(long courtId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken = default);
    Task<int> GetTodayBookingsCountAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default);
    Task<int> GetBlockedSlotsCountAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default);
    Task<int> GetActiveHandlersCountAsync(long arenaId, CancellationToken cancellationToken = default);
    Task<bool> HasBookingConflictAsync(long courtId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken = default);
    Task<OfflineBookingResponse> CreateOfflineBookingAsync(CreateOfflineBookingRequest request, string bookingReference, CancellationToken cancellationToken = default);
}
