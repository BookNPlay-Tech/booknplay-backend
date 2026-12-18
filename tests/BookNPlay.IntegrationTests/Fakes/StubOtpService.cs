using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;

namespace BookNPlay.IntegrationTests.Fakes;

public sealed class StubOtpService : IOtpService
{
    public Task<OtpResponse> SendOtpAsync(
        SendOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new OtpResponse(true, "OTP sent successfully.", 300));
    }

    public Task<OtpResponse> VerifyOtpAsync(
        VerifyOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(new OtpResponse(true, "OTP verified successfully."));
    }
}
