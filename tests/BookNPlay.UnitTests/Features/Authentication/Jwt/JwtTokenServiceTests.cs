using System.IdentityModel.Tokens.Jwt;
using BookNPlay.Application.Features.Authentication.Jwt.Settings;
using BookNPlay.Infrastructure.Features.Authentication.Jwt;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace BookNPlay.UnitTests.Features.Authentication.Jwt;

public sealed class JwtTokenServiceTests
{
    private const string Issuer = "BookNPlay";
    private const string Audience = "BookNPlay.Client";
    private const string SigningKey = "0123456789abcdef0123456789abcdef0123456789abcdef";

    [Fact]
    public void CreateAccessToken_IncludesExpectedClaimsAndMetadata()
    {
        var service = CreateService();
        var userId = Guid.NewGuid();
        var before = DateTimeOffset.UtcNow;

        var accessToken = service.CreateAccessToken(userId, "PLAYER", "player@example.com");

        var token = new JwtSecurityTokenHandler().ReadJwtToken(accessToken.Token);

        Assert.Equal(Issuer, token.Issuer);
        Assert.Equal(Audience, token.Audiences.Single());
        Assert.Equal(userId.ToString(), token.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Sub).Value);
        Assert.Equal("PLAYER", token.Claims.Single(c => c.Type == "role").Value);
        Assert.Equal("player@example.com", token.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.False(string.IsNullOrWhiteSpace(token.Claims.Single(c => c.Type == JwtRegisteredClaimNames.Jti).Value));
        Assert.True(long.Parse(token.Claims.Single(c => c.Type == "auth_time").Value) >= before.ToUnixTimeSeconds());
        Assert.True(token.ValidTo > before.UtcDateTime);
        Assert.True(accessToken.ExpiresAt > before);
    }

    [Fact]
    public void CreateAccessToken_WithAuthenticatedAt_PreservesOriginalAuthTime()
    {
        var service = CreateService();
        var authenticatedAt = DateTimeOffset.UtcNow.AddMinutes(-30);

        var accessToken = service.CreateAccessToken(
            Guid.NewGuid(),
            "PLAYER",
            authenticatedAt: authenticatedAt);

        var token = new JwtSecurityTokenHandler().ReadJwtToken(accessToken.Token);

        Assert.Equal(
            authenticatedAt.ToUnixTimeSeconds(),
            long.Parse(token.Claims.Single(c => c.Type == "auth_time").Value));
    }

    [Fact]
    public void CreateAccessToken_WithoutEmail_OmitsEmailClaim()
    {
        var service = CreateService();

        var accessToken = service.CreateAccessToken(Guid.NewGuid(), "PLAYER");

        var token = new JwtSecurityTokenHandler().ReadJwtToken(accessToken.Token);

        Assert.DoesNotContain(token.Claims, claim => claim.Type == JwtRegisteredClaimNames.Email);
    }

    [Fact]
    public void CreateAccessToken_RejectsMissingSigningKey()
    {
        var settings = new JwtSettings
        {
            Issuer = Issuer,
            Audience = Audience,
            Key = string.Empty,
            AccessTokenMinutes = 60
        };
        var service = new JwtTokenService(Options.Create(settings));

        Assert.ThrowsAny<Exception>(() =>
            service.CreateAccessToken(Guid.NewGuid(), "PLAYER"));
    }

    private static JwtTokenService CreateService()
    {
        var settings = new JwtSettings
        {
            Issuer = Issuer,
            Audience = Audience,
            Key = SigningKey,
            AccessTokenMinutes = 60
        };

        return new JwtTokenService(Options.Create(settings));
    }
}
