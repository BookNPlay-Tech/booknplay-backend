namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record BlockedSlotResponse(
    long Id,
    long CourtId,
    long ArenaId,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    string Reason,
    string? BlockType,
    Guid CreatedBy,
    DateTimeOffset CreatedAt);
