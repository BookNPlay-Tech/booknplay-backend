using BookNPlay.Application.Features.Authentication.Google.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Authentication.Google.Validators;

public sealed class GoogleLoginResponseValidator : AbstractValidator<GoogleLoginResponse>
{
    public GoogleLoginResponseValidator()
    {
        RuleFor(response => response.AccessToken)
            .NotEmpty()
            .WithMessage("Access token is required.");

        RuleFor(response => response.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(response => response.FullName)
            .NotEmpty()
            .WithMessage("Full name is required.")
            .MaximumLength(150)
            .WithMessage("Full name must not exceed 150 characters.");

        RuleFor(response => response.Email)
            .EmailAddress()
            .WithMessage("Email address is not valid.")
            .MaximumLength(256)
            .WithMessage("Email must not exceed 256 characters.")
            .When(response => !string.IsNullOrWhiteSpace(response.Email));

        RuleFor(response => response.RoleCode)
            .NotEmpty()
            .WithMessage("Role code is required.")
            .MaximumLength(40)
            .WithMessage("Role code must not exceed 40 characters.");
    }
}
