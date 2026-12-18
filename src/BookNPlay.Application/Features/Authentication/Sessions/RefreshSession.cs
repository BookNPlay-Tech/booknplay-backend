namespace BookNPlay.Application.Features.Authentication.Sessions;

public sealed record RefreshSession(Guid UserId, DateTimeOffset AuthenticatedAt);
