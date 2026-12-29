namespace BookNPlay.Application.Features.Authentication.Google.DTOs;

public sealed record GoogleUserInfo(
    string Subject,
    string? Email,
    bool EmailVerified,
    string? Name,
    string? PictureUrl);
