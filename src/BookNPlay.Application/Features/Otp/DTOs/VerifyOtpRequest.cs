using BookNPlay.Domain.Enums.Identity;


namespace BookNPlay.Application.Features.Otp.DTOs
{
    public sealed record VerifyOtpRequest(
        string PhoneNumber,
        string Otp,
        OtpPurpose Purpose,
        string? ReferenceId = null);
}
