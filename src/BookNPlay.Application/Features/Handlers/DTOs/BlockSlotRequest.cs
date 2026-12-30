namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record BlockSlotRequest(
    long ArenaId,
    long CourtId,
    Guid HandlerUserId,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    string Reason,
    string BlockType // Maintenance | Private
);
