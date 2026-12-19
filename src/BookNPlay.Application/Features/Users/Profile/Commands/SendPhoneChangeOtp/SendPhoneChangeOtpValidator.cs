using FluentValidation;

namespace BookNPlay.Application.Features.Users.Profile.Commands.SendPhoneChangeOtp;

public sealed class SendPhoneChangeOtpValidator : AbstractValidator<SendPhoneChangeOtpCommand>
{
    public SendPhoneChangeOtpValidator()
    {
        RuleFor(x => x.PhoneNumber)
            .NotEmpty()
            .MaximumLength(16)
            .Matches(@"^\+[1-9]\d{7,14}$")
            .WithMessage("Enter a valid phone number with country code, e.g. +971501234567.");
    }
}