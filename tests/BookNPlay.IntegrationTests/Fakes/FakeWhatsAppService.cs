using BookNPlay.Application.Features.Otp.Interfaces;

namespace BookNPlay.IntegrationTests.Fakes;

public sealed class FakeWhatsAppService : IOtpDeliveryService
{
    public string? LastPhoneNumber { get; private set; }
    public string? LastOtp { get; private set; }
    public int CallCount { get; private set; }
    public Exception? ExceptionToThrow { get; set; }

    public Task SendOtpMessageAsync(
        string phoneNumber,
        string otp,
        CancellationToken cancellationToken = default)
    {
        CallCount++;

        if (ExceptionToThrow is not null)
        {
            throw ExceptionToThrow;
        }

        LastPhoneNumber = phoneNumber;
        LastOtp = otp;
        return Task.CompletedTask;
    }
}
