using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.SportFormats.DTOs;

public sealed record CreateSportFormatRequest(
    long SportId,
    string Name,
    int PlayersPerSide,
    int MinimumStarters,
    int MaximumSubstitutes,
    int? DurationMinutes);

public sealed record UpdateSportFormatRequest(
    string Name,
    int PlayersPerSide,
    int MinimumStarters,
    int MaximumSubstitutes,
    int? DurationMinutes,
    bool IsActive);

public sealed record SportFormatResponse(
    long Id,
    long SportId,
    string Name,
    int PlayersPerSide,
    int MinimumStarters,
    int MaximumSubstitutes,
    int? DurationMinutes,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);