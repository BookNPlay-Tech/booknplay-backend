using FluentValidation;

namespace BookNPlay.Application.Features.Users.Profile.Commands.VerifyPhoneChangeOtp;

public sealed class VerifyPhoneChangeOtpValidator : AbstractValidator<VerifyPhoneChangeOtpCommand>
{
    public VerifyPhoneChangeOtpValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .MaximumLength(16)
            .Matches(@"^\+[1-9]\d{7,14}$")
            .WithMessage("Enter a valid phone number with country code.");

        RuleFor(x => x.Otp)
            .NotEmpty()
            .Matches(@"^\d{4,9}$")
            .WithMessage("OTP must contain 4 to 9 digits.");
    }
}