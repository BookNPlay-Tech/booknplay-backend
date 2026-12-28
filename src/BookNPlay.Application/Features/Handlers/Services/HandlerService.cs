using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;

namespace BookNPlay.Application.Features.Handlers.Services;

public sealed class HandlerService : IHandlerService
{
    private readonly IHandlerRepository _handlerRepository;

    public HandlerService(IHandlerRepository handlerRepository)
    {
        _handlerRepository = handlerRepository;
    }

    public async Task<HandlerAssignmentResponse> InviteAsync(InviteHandlerRequest request, Guid invitedBy, CancellationToken cancellationToken = default)
    {
        var actorId = request.InvitedBy != Guid.Empty ? request.InvitedBy : invitedBy;
        if (actorId == Guid.Empty)
        {
            throw new ValidationException("InvitedBy is required.");
        }

        var permissionIds = (request.PermissionIds ?? new List<int>())
            .Distinct()
            .ToList();

        await EnsurePermissionsExistAsync(permissionIds, cancellationToken);

        var exists = await _handlerRepository.HasActiveAssignmentAsync(request.ArenaId, request.HandlerUserId, cancellationToken);
        if (exists)
        {
            throw new ConflictException("Handler is already assigned to this arena.");
        }

        try
        {
            var id = await _handlerRepository.CreateAssignmentAsync(request.ArenaId, request.HandlerUserId, actorId, permissionIds, cancellationToken);
            return await GetByIdAsync(id, cancellationToken);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("already assigned", StringComparison.OrdinalIgnoreCase))
        {
            throw new ConflictException("Handler is already assigned to this arena.");
        }
    }

    public async Task<HandlerAssignmentResponse> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var assignment = await _handlerRepository.GetByIdAsync(id, cancellationToken);
        if (assignment is null)
        {
            throw new NotFoundException("Handler assignment not found.");
        }

        return assignment;
    }

    public async Task<IReadOnlyList<HandlerAssignmentResponse>> GetByArenaIdAsync(long arenaId, CancellationToken cancellationToken = default)
    {
        if (arenaId <= 0)
        {
            throw new ValidationException("ArenaId must be greater than 0.");
        }

        return await _handlerRepository.GetByArenaIdAsync(arenaId, cancellationToken);
    }

    public async Task<HandlerAssignmentResponse> UpdatePermissionsAsync(long id, UpdateHandlerPermissionsRequest request, Guid grantedBy, CancellationToken cancellationToken = default)
    {
        var actorId = request.GrantedBy != Guid.Empty ? request.GrantedBy : grantedBy;
        if (actorId == Guid.Empty)
        {
            throw new ValidationException("GrantedBy is required.");
        }

        _ = await GetByIdAsync(id, cancellationToken);

        var permissionIds = (request.PermissionIds ?? new List<int>())
            .Distinct()
            .ToList();

        await EnsurePermissionsExistAsync(permissionIds, cancellationToken);
        await _handlerRepository.ReplacePermissionsAsync(id, actorId, permissionIds, cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public Task<IReadOnlyList<HandlerPermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return _handlerRepository.GetAllPermissionsAsync(cancellationToken);
    }

    private async Task EnsurePermissionsExistAsync(IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken)
    {
        if (permissionIds.Count == 0)
        {
            return;
        }

        var permissions = await _handlerRepository.GetPermissionsByIdsAsync(permissionIds, cancellationToken);
        if (permissions.Count != permissionIds.Count)
        {
            throw new ValidationException("One or more permission IDs are invalid.");
        }
    }
}
