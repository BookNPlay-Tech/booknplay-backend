using System.Text;
using BookNPlay.API.Features.Authentication.Cookies;
using BookNPlay.Application.Features.Authentication.Sessions;
using BookNPlay.Application.Features.Authentication.Jwt.Settings;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace BookNPlay.API.Features.Authentication.Extensions;

public static class JwtAuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSettings = configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>();

        if (jwtSettings is null
            || string.IsNullOrWhiteSpace(jwtSettings.Issuer)
            || string.IsNullOrWhiteSpace(jwtSettings.Audience)
            || string.IsNullOrWhiteSpace(jwtSettings.Key))
        {
            throw new InvalidOperationException(
                "JWT configuration is missing. Configure 'Jwt:Issuer', 'Jwt:Audience' and 'Jwt:Key'.");
        }

        if (Encoding.UTF8.GetByteCount(jwtSettings.Key) < 32)
        {
            throw new InvalidOperationException(
                "JWT key must be at least 32 bytes long for HS256 signing.");
        }

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];

                        var requestPath = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(accessToken)
                            && requestPath.StartsWithSegments("/hubs/notifications"))
                        {
                            context.Token = accessToken;
                        }

                        if (context.Token == null && !context.Request.Headers.ContainsKey("Authorization"))
                            context.Token = context.Request.Cookies[BrowserSession.Access];
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = async context =>
                    {
                        var token = ((Microsoft.IdentityModel.JsonWebTokens.JsonWebToken)context.SecurityToken).EncodedToken;
                        if (configuration.GetValue<bool>("Auth:EnableDevToken") &&
                            context.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment() &&
                            context.Request.Headers.ContainsKey("Authorization")) return;
                        var sessions = context.HttpContext.RequestServices.GetRequiredService<ISessionStore>();
                        if (!Guid.TryParse(context.Principal?.FindFirst("sub")?.Value, out var id) ||
                            !await sessions.Active(BrowserSession.Hash(token), id, context.Principal!.FindFirst("role")!.Value))
                            context.Fail("Session no longer active.");
                    }
                };
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtSettings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtSettings.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtSettings.Key)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };
                
            });

        services.AddAuthorization();

        return services;
    }
}
