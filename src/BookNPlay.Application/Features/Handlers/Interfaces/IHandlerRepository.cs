using BookNPlay.Application.Features.Handlers.DTOs;

namespace BookNPlay.Application.Features.Handlers.Interfaces;

public interface IHandlerRepository
{
    Task<HandlerAssignmentResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HandlerAssignmentResponse>> GetByArenaIdAsync(long arenaId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HandlerPermissionDto>> GetPermissionsByIdsAsync(IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HandlerPermissionDto>> GetAllPermissionsAsync(CancellationToken cancellationToken = default);
    Task<bool> HasActiveAssignmentAsync(long arenaId, Guid handlerUserId, CancellationToken cancellationToken = default);
    Task<long> CreateAssignmentAsync(long arenaId, Guid handlerUserId, Guid invitedBy, IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default);
    Task ReplacePermissionsAsync(long assignmentId, Guid grantedBy, IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default);
    Task UpdateStatusAsync(long assignmentId, string status, CancellationToken cancellationToken = default);
    Task<HandlerAssignmentResponse?> GetActiveAssignmentAsync(long arenaId, Guid handlerUserId, CancellationToken cancellationToken = default);
}
