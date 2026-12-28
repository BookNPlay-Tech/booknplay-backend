namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record HandlerAssignmentResponse(
    long Id,
    long ArenaId,
    Guid HandlerUserId,
    string Status,
    DateTimeOffset InvitedAt,
    DateTimeOffset? AcceptedAt,
    DateTimeOffset? RevokedAt,
    IReadOnlyList<HandlerPermissionDto> Permissions);
