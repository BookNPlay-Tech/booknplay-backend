using System.ComponentModel.DataAnnotations;

namespace BookNPlay.API.Features.Authentication.Models;

public sealed class VerifyAuthOtpRequest
{
    [Required, RegularExpression("^[A-F0-9]{64}$")]
    public required string ChallengeId { get; init; }

    [Required, RegularExpression(@"^\+91[6-9][0-9]{9}$")]
    public required string PhoneNumber { get; init; }

    [Required]
    public required string Otp { get; init; }
}
