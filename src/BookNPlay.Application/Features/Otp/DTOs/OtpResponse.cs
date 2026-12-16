namespace BookNPlay.Application.Features.Otp.DTOs
{
    public sealed record OtpResponse(
        bool Success,
        string Message,
        int? ExpiresInSeconds = null,
        int? RetryAfterSeconds = null);
}
