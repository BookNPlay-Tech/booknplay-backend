

using BookNPlay.Application.Features.Otp.DTOs;

namespace BookNPlay.Application.Features.Otp.Interfaces
{
    public interface IOtpService
    {
        Task<OtpResponse> SendOtpAsync(
            SendOtpRequest request,
            CancellationToken cancellationToken = default);

        Task<OtpResponse> VerifyOtpAsync(
            VerifyOtpRequest request,
            CancellationToken cancellationToken = default);
    }
}
