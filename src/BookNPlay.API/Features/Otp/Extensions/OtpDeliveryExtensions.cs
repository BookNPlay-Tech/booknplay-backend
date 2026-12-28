using BookNplay.Infrastructure.Features.Otp.Mock;
using BookNPlay.Application.Features.Otp.Interfaces;

namespace BookNPlay.API.Features.Otp.Extensions;

public static class OtpDeliveryExtensions
{
    public static IServiceCollection AddOtpDelivery(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var provider = configuration["OtpDelivery:Provider"]?.Trim() ?? "WhatsApp";

        if (provider.Equals("Mock", StringComparison.OrdinalIgnoreCase))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException(
                    "Mock OTP delivery is only available in Development.");

            services.AddSingleton<IOtpDeliveryService, MockOtpDeliveryService>();
        }
        else if (provider.Equals("WhatsApp", StringComparison.OrdinalIgnoreCase))
        {
            services.AddWhatsAppMessaging(configuration);
        }
        else
        {
            throw new InvalidOperationException(
                $"Unsupported OTP delivery provider '{provider}'. Use 'WhatsApp' or 'Mock'.");
        }

        return services;
    }
}
