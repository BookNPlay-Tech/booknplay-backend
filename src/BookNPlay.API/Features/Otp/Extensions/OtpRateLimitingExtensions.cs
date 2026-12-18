using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace BookNPlay.API.Features.Otp.Extensions;

public static class OtpRateLimitingExtensions
{
    public static IServiceCollection AddOtpRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy("auth-start", PerIp);
            options.AddPolicy("otp", PerIp);

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode =
                    StatusCodes.Status429TooManyRequests;

                var path = context.HttpContext.Request.Path;
                var authStart = path.StartsWithSegments("/api/auth/register") ||
                    path.StartsWithSegments("/api/auth/password");
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new
                    {
                        message = authStart
                            ? "Too many registration or sign-in attempts. Please try again later."
                            : "Too many OTP requests. Please try again later."
                    },
                    cancellationToken);
            };
        });

        return services;
    }

    private static RateLimitPartition<string> PerIp(HttpContext httpContext) =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            });
}
