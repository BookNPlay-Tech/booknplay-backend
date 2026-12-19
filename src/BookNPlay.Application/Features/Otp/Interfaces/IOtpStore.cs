namespace BookNPlay.Application.Features.Otp.Interfaces
{
    public interface IOtpStore
    {
        Task<bool> StoreOtpAsync(
            string key,
            string value,
            TimeSpan expiry,
            CancellationToken cancellationToken = default);

        Task<string?> GetOtpHashAsync(
            string key,
            CancellationToken cancellationToken = default);

        Task<TimeSpan?> GetTimeToLiveAsync(
            string key,
            CancellationToken cancellationToken = default);

        Task<long> GetAttemptCountAsync(
            string key,
            CancellationToken cancellationToken = default);

        Task<long> IncrementAttemptCountAsync(
            string key,
            TimeSpan expiry,
            CancellationToken cancellationToken = default);

        Task DeleteOtpAsync(
            string key,
            CancellationToken cancellationToken = default);
    }
}
