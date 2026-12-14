namespace BookNPlay.Application.Features.Authentication.Jwt.Models;

public sealed record AccessToken(string Token, DateTimeOffset ExpiresAt);
