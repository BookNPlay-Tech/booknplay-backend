using BookNPlay.Domain.Enums.Identity;

namespace BookNPlay.Application.Features.Otp.DTOs
{
    public sealed record SendOtpRequest(
        string PhoneNumber,
        OtpPurpose Purpose,
        string? ReferenceId = null);
}
