using BookNPlay.Application.Features.SportFormats.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.SportFormats.Validators;

// Mirrors ck_sport_formats_* constraints in 003_create_sports_catalog.sql, plus sensible upper bounds.
public sealed class CreateSportFormatRequestValidator : AbstractValidator<CreateSportFormatRequest>
{
    public CreateSportFormatRequestValidator()
    {
        RuleFor(x => x.SportId).GreaterThan(0);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PlayersPerSide).InclusiveBetween(1, 30);
        RuleFor(x => x.MinimumStarters)
            .InclusiveBetween(1, 30)
            .LessThanOrEqualTo(x => x.PlayersPerSide)
            .WithMessage("Minimum starters cannot exceed players per side.");
        RuleFor(x => x.MaximumSubstitutes).InclusiveBetween(0, 20);
        RuleFor(x => x.DurationMinutes)
            .Must(d => d is null || (d >= 5 && d <= 300))
            .WithMessage("Duration must be between 5 and 300 minutes.");
    }
}

public sealed class UpdateSportFormatRequestValidator : AbstractValidator<UpdateSportFormatRequest>
{
    public UpdateSportFormatRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PlayersPerSide).InclusiveBetween(1, 30);
        RuleFor(x => x.MinimumStarters)
            .InclusiveBetween(1, 30)
            .LessThanOrEqualTo(x => x.PlayersPerSide)
            .WithMessage("Minimum starters cannot exceed players per side.");
        RuleFor(x => x.MaximumSubstitutes).InclusiveBetween(0, 20);
        RuleFor(x => x.DurationMinutes)
            .Must(d => d is null || (d >= 5 && d <= 300))
            .WithMessage("Duration must be between 5 and 300 minutes.");
    }
}