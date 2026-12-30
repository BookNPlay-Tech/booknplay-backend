using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Application.Features.Handlers.Services;

namespace BookNPlay.UnitTests.Handlers;

public class HandlerOperationsServiceTests
{
    [Fact]
    public async Task BlockSlotAsync_WhenCourtNotInArena_ThrowsValidationException()
    {
        var repo = new FakeHandlerOperationsRepository { CourtBelongs = false };
        var handlerService = new FakeHandlerService();
        var service = new HandlerOperationsService(repo, handlerService);

        var request = new BlockSlotRequest(1, 10, Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "maintenance", "Maintenance");

        await Assert.ThrowsAsync<ValidationException>(() => service.BlockSlotAsync(request));
    }

    [Fact]
    public async Task BlockSlotAsync_WhenOverlapExists_ThrowsConflictException()
    {
        var repo = new FakeHandlerOperationsRepository { CourtBelongs = true, BlockOverlap = true };
        var handlerService = new FakeHandlerService();
        var service = new HandlerOperationsService(repo, handlerService);

        var request = new BlockSlotRequest(1, 10, Guid.NewGuid(), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "private", "Private");

        await Assert.ThrowsAsync<ConflictException>(() => service.BlockSlotAsync(request));
    }

    [Fact]
    public async Task CreateOfflineBookingAsync_WhenBookingConflict_ThrowsConflictException()
    {
        var repo = new FakeHandlerOperationsRepository { CourtBelongs = true, BookingConflict = true };
        var handlerService = new FakeHandlerService();
        var service = new HandlerOperationsService(repo, handlerService);

        var request = new CreateOfflineBookingRequest(1, 10, Guid.NewGuid(), 5, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), "Walk In", "9999999999", null, 100, "INR");

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateOfflineBookingAsync(request));
    }

    [Fact]
    public async Task GetDashboardAsync_WhenHandlerNotActiveInArena_ThrowsForbiddenException()
    {
        var repo = new FakeHandlerOperationsRepository();
        var handlerService = new FakeHandlerService { ActiveAssignmentInArena = false };
        var service = new HandlerOperationsService(repo, handlerService);

        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetDashboardAsync(1, DateOnly.FromDateTime(DateTime.UtcNow), Guid.NewGuid()));
    }

    private sealed class FakeHandlerService : IHandlerService
    {
        public bool ActiveAssignmentInArena { get; set; } = true;

        public Task<HandlerAssignmentResponse> InviteAsync(InviteHandlerRequest request, Guid invitedBy, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HandlerAssignmentResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<HandlerAssignmentResponse>> GetByArenaIdAsync(long arenaId, CancellationToken cancellationToken = default)
        {
            var list = ActiveAssignmentInArena
                ? new List<HandlerAssignmentResponse> { new HandlerAssignmentResponse(1, arenaId, Guid.Empty, "Active", DateTimeOffset.UtcNow, null, null, new List<HandlerPermissionDto>()) }
                : new List<HandlerAssignmentResponse>();
            // return assignment matching any user for this fake by making HandlerUserId empty? We'll handle by overriding in test if needed.
            return Task.FromResult<IReadOnlyList<HandlerAssignmentResponse>>(list);
        }
        public Task<HandlerAssignmentResponse> UpdatePermissionsAsync(long id, UpdateHandlerPermissionsRequest request, Guid grantedBy, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<IReadOnlyList<HandlerPermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<HandlerAssignmentResponse> UpdateStatusAsync(long id, UpdateHandlerStatusRequest request, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task EnsureCanPerformAsync(long arenaId, Guid handlerUserId, string permissionCode, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class FakeHandlerOperationsRepository : IHandlerOperationsRepository
    {
        public bool CourtBelongs { get; set; } = true;
        public bool BlockOverlap { get; set; }
        public bool BookingConflict { get; set; }

        public Task<long> CreateBlockedSlotAsync(long courtId, Guid createdBy, DateTimeOffset startAt, DateTimeOffset endAt, string reason, CancellationToken cancellationToken = default) => Task.FromResult(1L);
        public Task<IReadOnlyList<BlockedSlotResponse>> GetBlockedSlotsAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<BlockedSlotResponse>>(new List<BlockedSlotResponse>());
        public Task<bool> CourtBelongsToArenaAsync(long arenaId, long courtId, CancellationToken cancellationToken = default) => Task.FromResult(CourtBelongs);
        public Task<bool> HasBlockedOverlapAsync(long courtId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken = default) => Task.FromResult(BlockOverlap);
        public Task<int> GetTodayBookingsCountAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> GetBlockedSlotsCountAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<int> GetActiveHandlersCountAsync(long arenaId, CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task<bool> HasBookingConflictAsync(long courtId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken = default) => Task.FromResult(BookingConflict);
        public Task<OfflineBookingResponse> CreateOfflineBookingAsync(CreateOfflineBookingRequest request, string bookingReference, CancellationToken cancellationToken = default)
            => Task.FromResult(new OfflineBookingResponse(1, bookingReference, request.ArenaId, request.CourtId, request.SportFormatId, request.HandlerUserId, "WalkIn", "Confirmed", request.StartAt, request.EndAt, request.AmountTotal, request.CurrencyCode, request.CustomerName, request.CustomerPhone, request.Notes));
    }
}
