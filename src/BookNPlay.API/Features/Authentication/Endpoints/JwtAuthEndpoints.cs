using System.Security.Claims;
using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.API.Features.Authentication.Models;
using BookNPlay.Application.Features.Authentication.Jwt.Interfaces;

namespace BookNPlay.API.Features.Authentication.Endpoints;

public static class JwtAuthEndpoints
{
    public static IEndpointRouteBuilder MapJwtAuthEndpoints(
        this IEndpointRouteBuilder endpoints,
        IHostEnvironment environment, bool enableDevToken)
    {
        if (environment.IsDevelopment() && enableDevToken)
        {
            endpoints
                .MapPost("/api/auth/dev-token", (
                    DevTokenRequest request,
                    IJwtTokenService tokenService) =>
                {
                    var token = tokenService.CreateAccessToken(
                        request.UserId,
                        request.RoleCode,
                        request.Email);

                    return Results.Ok(token);
                })
                .WithName("CreateDevToken")
                .WithTags("Auth");
        }

        endpoints
            .MapGet("/api/auth/me", async (ClaimsPrincipal user, IAccounts accounts) =>
            {
                if (Guid.TryParse(user.FindFirst("sub")?.Value, out var id) && await accounts.Read(id) is { } profile)
                    return Results.Ok(profile);
                if (!enableDevToken || !environment.IsDevelopment()) return Results.Unauthorized();
                return Results.Ok(new
                {
                    UserId = user.FindFirst("sub")?.Value,
                    Role = user.FindFirst("role")?.Value,
                    Email = user.FindFirst("email")?.Value
                });
            })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithTags("Auth");

        return endpoints;
    }
}
