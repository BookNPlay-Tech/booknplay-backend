using BookNPlay.Application.Features.Authentication.Google.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Authentication.Google.Validators;

public sealed class GoogleLoginRequestValidator : AbstractValidator<GoogleLoginRequest>
{
    public GoogleLoginRequestValidator()
    {
        RuleFor(request => request.IdToken)
            .NotEmpty()
            .WithMessage("Google ID token is required.")
            .MaximumLength(4096)
            .WithMessage("Google ID token must not exceed 4096 characters.");
    }
}
