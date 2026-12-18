using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace BookNPlay.API.Features.Otp.Extensions;

public static class OtpRateLimitingExtensions
{
    public static IServiceCollection AddOtpRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.AddPolicy("otp", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString()
                        ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode =
                    StatusCodes.Status429TooManyRequests;

                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { message = "Too many OTP requests. Please try again later." },
                    cancellationToken);
            };
        });

        return services;
    }
}
