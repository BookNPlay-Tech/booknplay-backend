using BookNPlay.Application.Features.Otp.Interfaces;
using Microsoft.Extensions.Logging;

namespace BookNplay.Infrastructure.Features.Otp.Mock;

public sealed class MockOtpDeliveryService(
    ILogger<MockOtpDeliveryService> logger) : IOtpDeliveryService
{
    public Task SendOtpMessageAsync(
        string phoneNumber,
        string otp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var phoneSuffix = phoneNumber.Length > 4 ? phoneNumber[^4..] : phoneNumber;
        logger.LogInformation(
            "Development mock OTP for phone ending {PhoneSuffix}: {Otp}",
            phoneSuffix,
            otp);

        return Task.CompletedTask;
    }
}
