namespace BookNPlay.Application.Features.Users.Profile.DTOs;

public sealed record ProfileImageUpdateResultDto(bool UserFound, string? OldPublicId);