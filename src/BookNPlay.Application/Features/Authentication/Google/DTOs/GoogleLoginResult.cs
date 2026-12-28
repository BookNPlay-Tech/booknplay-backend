using BookNPlay.Domain.Enums.Identity;

namespace BookNPlay.Application.Features.Authentication.Google.DTOs;

public sealed record GoogleLoginResult(
    Guid UserId,
    string FullName,
    string? Email,
    string RoleCode,
    AccountStatus AccountStatus,
    bool IsNewUser,
    bool LinkRequired = false,
    string? LinkChallengeId = null);
