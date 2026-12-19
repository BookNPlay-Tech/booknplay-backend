using BookNplay.Infrastructure.Features.Otp.WhatsApp;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using Microsoft.Extensions.Options;

namespace BookNPlay.API.Features.Otp.Extensions;

public static class WhatsAppServiceExtensions
{
    public static IServiceCollection AddWhatsAppMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<WhatsAppSettings>()
            .Bind(configuration.GetSection("WhatsApp"))
            .Validate(
                settings => Uri.TryCreate(
                    settings.BaseUrl,
                    UriKind.Absolute,
                    out _),
                "WhatsApp BaseUrl must be an absolute URL.")
            .Validate(
                settings => System.Text.RegularExpressions.Regex.IsMatch(
                    settings.ApiVersion,
                    @"^v\d+\.\d+$"),
                "WhatsApp ApiVersion must look like v23.0.")
            .Validate(
                settings => !string.IsNullOrWhiteSpace(settings.PhoneNumberId),
                "WhatsApp PhoneNumberId is not configured.")
            .Validate(
                settings => !string.IsNullOrWhiteSpace(settings.AccessToken),
                "WhatsApp AccessToken is not configured.")
            .Validate(
                settings => !string.IsNullOrWhiteSpace(settings.TemplateName),
                "WhatsApp TemplateName is not configured.")
            .ValidateOnStart();

        services.AddHttpClient<IOtpDeliveryService, WhatsAppService>(
            (serviceProvider, client) =>
            {
                var settings = serviceProvider
                    .GetRequiredService<IOptions<WhatsAppSettings>>()
                    .Value;

                client.BaseAddress = new Uri(
                    settings.BaseUrl.TrimEnd('/') + "/");
            });

        return services;
    }
}
