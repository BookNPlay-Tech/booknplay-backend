using BookNPlay.Application.Features.Handlers.DTOs;

namespace BookNPlay.Application.Features.Handlers.Interfaces;

public interface IHandlerService
{
    Task<HandlerAssignmentResponse> InviteAsync(InviteHandlerRequest request, Guid invitedBy, CancellationToken cancellationToken = default);
    Task<HandlerAssignmentResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HandlerAssignmentResponse>> GetByArenaIdAsync(long arenaId, CancellationToken cancellationToken = default);
    Task<HandlerAssignmentResponse> UpdatePermissionsAsync(long id, UpdateHandlerPermissionsRequest request, Guid grantedBy, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HandlerPermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken = default);
    Task<HandlerAssignmentResponse> UpdateStatusAsync(long id, UpdateHandlerStatusRequest request, CancellationToken cancellationToken = default);
    Task EnsureCanPerformAsync(long arenaId, Guid handlerUserId, string permissionCode, CancellationToken cancellationToken = default);
}
