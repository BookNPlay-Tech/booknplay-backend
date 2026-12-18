using BookNPlay.Application.Features.Authentication.Jwt.Models;

namespace BookNPlay.Application.Features.Authentication.Jwt.Interfaces;

public interface IJwtTokenService
{
    AccessToken CreateAccessToken(
        Guid userId,
        string roleCode,
        string? email = null,
        DateTimeOffset? authenticatedAt = null);
}
