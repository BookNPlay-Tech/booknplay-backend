namespace BookNPlay.Application.Features.Authentication.Google.DTOs;

public sealed record GoogleLoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid UserId,
    string FullName,
    string? Email,
    string RoleCode,
    bool IsNewUser);
