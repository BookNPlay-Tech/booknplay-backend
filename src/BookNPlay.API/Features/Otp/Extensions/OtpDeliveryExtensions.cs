using BookNplay.Infrastructure.Features.Otp.Mock;
using BookNPlay.Application.Features.Otp.Interfaces;
using Microsoft.Extensions.Options;
using System.Net.Sockets;

namespace BookNPlay.API.Features.Otp.Extensions;

public static class OtpDeliveryExtensions
{
    public static IServiceCollection AddOtpDelivery(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        // The new setting takes precedence; existing OtpDelivery:Provider configurations still work.
        var deliveryMode = configuration["Otp:DeliveryMode"];
        var provider = (string.IsNullOrWhiteSpace(deliveryMode)
            ? configuration["OtpDelivery:Provider"] ?? "WhatsApp"
            : deliveryMode).Trim();

        if (provider.Equals("Mock", StringComparison.OrdinalIgnoreCase))
        {
            if (!environment.IsDevelopment())
                throw new InvalidOperationException(
                    "Mock OTP delivery is only available in Development.");

            services.AddOptions<MockWhatsAppSettings>()
                .Bind(configuration.GetSection("MockWhatsApp"))
                .Validate(settings => !string.IsNullOrWhiteSpace(settings.SocketPath),
                    "MockWhatsApp SocketPath is required.")
                .ValidateOnStart();

            services.AddHttpClient<IOtpDeliveryService, MockOtpDeliveryService>(client =>
                {
                    client.BaseAddress = new Uri("http://gateway/");
                    client.Timeout = TimeSpan.FromSeconds(20);
                })
                .ConfigurePrimaryHttpMessageHandler(serviceProvider =>
                {
                    var path = serviceProvider
                        .GetRequiredService<IOptions<MockWhatsAppSettings>>()
                        .Value.SocketPath;

                    return new SocketsHttpHandler
                    {
                        ConnectCallback = async (_, cancellationToken) =>
                        {
                            var socket = new Socket(
                                AddressFamily.Unix,
                                SocketType.Stream,
                                ProtocolType.Unspecified);
                            try
                            {
                                await socket.ConnectAsync(
                                    new UnixDomainSocketEndPoint(path),
                                    cancellationToken);
                                return new NetworkStream(socket, ownsSocket: true);
                            }
                            catch
                            {
                                socket.Dispose();
                                throw;
                            }
                        }
                    };
                });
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
