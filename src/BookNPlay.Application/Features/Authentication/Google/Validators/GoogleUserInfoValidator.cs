using BookNPlay.Application.Features.Authentication.Google.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Authentication.Google.Validators;

public sealed class GoogleUserInfoValidator : AbstractValidator<GoogleUserInfo>
{
    public GoogleUserInfoValidator()
    {
        RuleFor(user => user.Subject)
            .NotEmpty()
            .WithMessage("Google subject is required.")
            .MaximumLength(255)
            .WithMessage("Google subject must not exceed 255 characters.");

        RuleFor(user => user.Email)
            .EmailAddress()
            .WithMessage("Email address is not valid.")
            .MaximumLength(256)
            .WithMessage("Email must not exceed 256 characters.")
            .When(user => !string.IsNullOrWhiteSpace(user.Email));

        RuleFor(user => user.Name)
            .MaximumLength(150)
            .WithMessage("Name must not exceed 150 characters.")
            .When(user => !string.IsNullOrWhiteSpace(user.Name));

        RuleFor(user => user.PictureUrl)
            .MaximumLength(500)
            .WithMessage("Picture URL must not exceed 500 characters.")
            .Must(BeAnAbsoluteUri)
            .WithMessage("Picture URL must be a valid absolute URL.")
            .When(user => !string.IsNullOrWhiteSpace(user.PictureUrl));
    }

    private static bool BeAnAbsoluteUri(string? value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out _);
    }
}
