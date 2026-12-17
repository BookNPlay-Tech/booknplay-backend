namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record InviteHandlerRequest(
    long ArenaId,
    Guid HandlerUserId,
    Guid InvitedBy,
    List<int> PermissionIds);
