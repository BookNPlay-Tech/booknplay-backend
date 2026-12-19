using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BookNPlay.Application.Features.Authentication.Jwt.Interfaces;
using BookNPlay.Application.Features.Authentication.Jwt.Models;
using BookNPlay.Application.Features.Authentication.Jwt.Settings;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BookNPlay.Infrastructure.Features.Authentication.Jwt;

public sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> options)
    {
        _settings = options.Value;
    }

    public AccessToken CreateAccessToken(
        Guid userId,
        string roleCode,
        string? email = null,
        DateTimeOffset? authenticatedAt = null)
    {
        var issuedAt = DateTimeOffset.UtcNow;
        var authTime = authenticatedAt ?? issuedAt;
        var expiresAt = issuedAt.AddMinutes(_settings.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new("role", roleCode),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(
                JwtRegisteredClaimNames.Iat,
                issuedAt.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64),
            new(
                "auth_time",
                authTime.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64)
        };

        if (!string.IsNullOrWhiteSpace(email))
        {
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, email));
        }

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var handler = new JwtSecurityTokenHandler();

        return new AccessToken(handler.WriteToken(token), expiresAt);
    }
}
