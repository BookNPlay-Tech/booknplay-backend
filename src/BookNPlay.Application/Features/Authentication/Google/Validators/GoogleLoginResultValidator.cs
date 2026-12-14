using BookNPlay.Application.Features.Authentication.Google.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Authentication.Google.Validators;

public sealed class GoogleLoginResultValidator : AbstractValidator<GoogleLoginResult>
{
    public GoogleLoginResultValidator()
    {
        RuleFor(result => result.UserId)
            .NotEmpty()
            .WithMessage("User ID is required.");

        RuleFor(result => result.FullName)
            .NotEmpty()
            .WithMessage("Full name is required.")
            .MaximumLength(150)
            .WithMessage("Full name must not exceed 150 characters.");

        RuleFor(result => result.Email)
            .EmailAddress()
            .WithMessage("Email address is not valid.")
            .MaximumLength(256)
            .WithMessage("Email must not exceed 256 characters.")
            .When(result => !string.IsNullOrWhiteSpace(result.Email));

        RuleFor(result => result.RoleCode)
            .NotEmpty()
            .WithMessage("Role code is required.")
            .MaximumLength(40)
            .WithMessage("Role code must not exceed 40 characters.");

        RuleFor(result => result.AccountStatus)
            .IsInEnum()
            .WithMessage("Account status is invalid.");
    }
}
