using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using BookNPlay.Application.Features.Otp.Exceptions;
using BookNPlay.Application.Features.Otp.Interfaces;
using Microsoft.Extensions.Logging;

namespace BookNplay.Infrastructure.Features.Otp.Mock;

public sealed class MockOtpDeliveryService(
    HttpClient httpClient,
    ILogger<MockOtpDeliveryService> logger) : IOtpDeliveryService
{
    private static readonly Regex IndianMobile = new(
        @"^91[6-9][0-9]{9}$",
        RegexOptions.Compiled);

    public async Task SendOtpMessageAsync(
        string phoneNumber,
        string otp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IndianMobile.IsMatch(phoneNumber))
            throw new OtpDeliveryException(
                "Invalid development WhatsApp recipient.");

        try
        {
            using var response = await httpClient.PostAsJsonAsync(
                "send",
                new { phoneNumber, otp },
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NoContent)
                return;

            logger.LogWarning(
                "Development WhatsApp gateway returned status {StatusCode}.",
                (int)response.StatusCode);
        }
        catch (HttpRequestException)
        {
            logger.LogWarning("Development WhatsApp gateway is unavailable.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Development WhatsApp gateway timed out.");
        }

        throw new OtpDeliveryException("Unable to deliver OTP message.");
    }
}
