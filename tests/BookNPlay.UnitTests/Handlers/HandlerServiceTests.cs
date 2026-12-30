using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Application.Features.Handlers.Services;

namespace BookNPlay.UnitTests.Handlers;

public class HandlerServiceTests
{
    [Fact]
    public async Task InviteAsync_WhenHandlerAlreadyAssigned_ThrowsConflictException()
    {
        var repo = new FakeHandlerRepository { ActiveAssignmentExists = true };
        var service = new HandlerService(repo);

        var request = new InviteHandlerRequest(1, Guid.NewGuid(), Guid.NewGuid(), new List<int> { 1 });

        await Assert.ThrowsAsync<ConflictException>(() => service.InviteAsync(request, request.InvitedBy));
    }

    [Fact]
    public async Task GetByIdAsync_WhenMissing_ThrowsNotFoundException()
    {
        var service = new HandlerService(new FakeHandlerRepository());

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(99));
    }

    [Fact]
    public async Task InviteAsync_WhenPermissionInvalid_ThrowsValidationException()
    {
        var repo = new FakeHandlerRepository();
        repo.PermissionsByIds = new List<HandlerPermissionDto>(); // none returned
        var service = new HandlerService(repo);

        var request = new InviteHandlerRequest(1, Guid.NewGuid(), Guid.NewGuid(), new List<int> { 999 });

        await Assert.ThrowsAsync<ValidationException>(() => service.InviteAsync(request, request.InvitedBy));
    }

    private sealed class FakeHandlerRepository : IHandlerRepository
    {
        public bool ActiveAssignmentExists { get; set; }
        public List<HandlerPermissionDto> PermissionsByIds { get; set; } = new() { new HandlerPermissionDto(1, "CHECK_IN", "Check-in") };
        public HandlerAssignmentResponse? Assignment { get; set; }

        public Task<HandlerAssignmentResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
            => Task.FromResult(id == 1 ? Assignment ?? new HandlerAssignmentResponse(1, 1, Guid.NewGuid(), "Invited", DateTimeOffset.UtcNow, null, null, new List<HandlerPermissionDto>()) : null);

        public Task<IReadOnlyList<HandlerAssignmentResponse>> GetByArenaIdAsync(long arenaId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<HandlerAssignmentResponse>>(new List<HandlerAssignmentResponse>());

        public Task<IReadOnlyList<HandlerPermissionDto>> GetPermissionsByIdsAsync(IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<HandlerPermissionDto>>(PermissionsByIds.Where(p => permissionIds.Contains(p.Id)).ToList());

        public Task<IReadOnlyList<HandlerPermissionDto>> GetAllPermissionsAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<HandlerPermissionDto>>(PermissionsByIds);

        public Task<bool> HasActiveAssignmentAsync(long arenaId, Guid handlerUserId, CancellationToken cancellationToken = default)
            => Task.FromResult(ActiveAssignmentExists);

        public Task<long> CreateAssignmentAsync(long arenaId, Guid handlerUserId, Guid invitedBy, IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default)
            => Task.FromResult(1L);

        public Task ReplacePermissionsAsync(long assignmentId, Guid grantedBy, IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task UpdateStatusAsync(long assignmentId, string status, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task<HandlerAssignmentResponse?> GetActiveAssignmentAsync(long arenaId, Guid handlerUserId, CancellationToken cancellationToken = default)
            => Task.FromResult<HandlerAssignmentResponse?>(null);
    }
}
