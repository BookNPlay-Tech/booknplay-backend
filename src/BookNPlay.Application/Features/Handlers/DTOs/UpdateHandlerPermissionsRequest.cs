namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record UpdateHandlerPermissionsRequest(
    Guid GrantedBy,
    List<int> PermissionIds);
