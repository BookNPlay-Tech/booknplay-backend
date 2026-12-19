namespace BookNPlay.Application.Features.Users.Profile.DTOs;

public sealed record ProfileImageDeleteResultDto(
    bool UserFound,
    string? OldImageUrl,
    string? OldPublicId
);