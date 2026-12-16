using BookNPlay.Application.Features.Otp.DTOs;


namespace BookNPlay.Application.Features.Otp.Interfaces
{
    public interface IOtpStore
    {
        Task<bool> StoreOtpAsync(string key,string otpHash,TimeSpan expiry,CancellationToken cancellationToken = default);

        Task<string?> GetOtpHashAsync(string key,CancellationToken cancellationToken = default);

        Task DeleteOtpAsync(string key,CancellationToken cancellationToken = default);
    }
}
