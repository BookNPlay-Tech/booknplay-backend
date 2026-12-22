namespace BookNPlay.Application.Features.Sports.DTOs;

public sealed record CreateSportRequest(string Name, string? Description, int Position);

public sealed record UpdateSportRequest(string Name, string? Description, int Position, bool IsActive);

public sealed record SportResponse(
    long Id,
    string Name,
    string? Description,
    bool IsActive,
    int Position,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);