namespace BookNPlay.API.Features.Authentication.Models;

public sealed record DevTokenRequest(
    Guid UserId,
    string RoleCode,
    string? Email = null);
