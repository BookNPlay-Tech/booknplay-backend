using BookNPlay.Application.Features.Authentication.Google.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Authentication.Google.Validators;

public sealed class GoogleLinkRequestValidator : AbstractValidator<GoogleLinkRequest>
{
    public GoogleLinkRequestValidator()
    {
        RuleFor(request => request.IdToken)
            .NotEmpty()
            .WithMessage("Google ID token is required.")
            .MaximumLength(4096)
            .WithMessage("Google ID token must not exceed 4096 characters.");

        RuleFor(request => request.ChallengeId)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Link challenge is required.")
            .Length(64)
            .WithMessage("Link challenge is invalid.")
            .Matches("^[A-Fa-f0-9]{64}$")
            .WithMessage("Link challenge is invalid.");
    }
}
