namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record UpdateHandlerStatusRequest(
    Guid ActorUserId,
    string Status);
