using BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;
using FluentValidation;

namespace BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;

public sealed class UpdateUserProfileValidator
    : AbstractValidator<UpdateUserProfileCommand>
{
    public UpdateUserProfileValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .WithMessage("Full name is required.")
            .MaximumLength(150)
            .WithMessage("Full name must not exceed 150 characters.");

        RuleFor(x => x.UserName)
            .MaximumLength(100)
            .WithMessage("Username must not exceed 100 characters.");

        RuleFor(x => x.City)
            .MaximumLength(100)
            .WithMessage("City must not exceed 100 characters.");

        RuleFor(x => x.DateOfBirth)
            .Must(dateOfBirth =>
                dateOfBirth == null || dateOfBirth.Value <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithMessage("Date of birth cannot be in the future.");

        RuleFor(x => x.Bio)
            .MaximumLength(500)
            .WithMessage("Bio must not exceed 500 characters.");

        RuleFor(x => x.PreferredLanguage)
            .MaximumLength(10)
            .WithMessage("Preferred language must not exceed 10 characters.");

        RuleFor(x => x.PreferredCity)
            .MaximumLength(100)
            .WithMessage("Preferred city must not exceed 100 characters.");
    }
}