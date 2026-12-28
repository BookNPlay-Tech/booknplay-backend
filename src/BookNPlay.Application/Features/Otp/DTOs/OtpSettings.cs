namespace BookNPlay.Application.Features.Otp.DTOs
{
    public sealed class OtpSettings
    {
        public int Length { get; set; } = 6;
        public int ExpiryInMinutes { get; set; } = 5;
        public int ResendCooldownInSeconds { get; set; } = 60;
        public int MaxVerificationAttempts { get; set; } = 5;
        public string HashingKey { get; set; } = string.Empty;

    }
}
