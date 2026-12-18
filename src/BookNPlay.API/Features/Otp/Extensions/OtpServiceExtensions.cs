using BookNplay.Infrastructure.Features.Otp.Redis;
using BookNPlay.API.Extensions;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Application.Features.Otp.Services;

namespace BookNPlay.API.Features.Otp.Extensions;

public static class OtpServiceExtensions
{
    public static IServiceCollection AddOtpServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<OtpSettings>()
            .Bind(configuration.GetSection("Otp"))
            .Validate(
                settings => settings.Length is >= 4 and <= 9,
                "OTP length must be between 4 and 9.")
            .Validate(
                settings => settings.ExpiryInMinutes > 0,
                "OTP expiry must be positive.")
            .Validate(
                settings => settings.ResendCooldownInSeconds >= 0,
                "OTP resend cooldown cannot be negative.")
            .Validate(
                settings => settings.MaxVerificationAttempts > 0,
                "OTP max verification attempts must be positive.")
            .Validate(
                settings => settings.HashingKey.Length >= 32,
                "OTP hashing key must be at least 32 characters.")
            .ValidateOnStart();

        services.AddRedisServices(configuration);
        services.AddScoped<IOtpStore, RedisOtpStore>();
        services.AddScoped<IOtpService, OtpService>();

        return services;
    }
}
