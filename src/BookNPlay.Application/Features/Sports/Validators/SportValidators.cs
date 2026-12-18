using BookNPlay.Application.Features.Sports.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Sports.Validators;

// Rules mirror the CHECK constraints and column sizes in 003_create_sports_catalog.sql.
public sealed class CreateSportRequestValidator : AbstractValidator<CreateSportRequest>
{
    public CreateSportRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100)
            .Must(name => name.Trim().Length >= 2)
            .WithMessage("Name must be at least 2 characters.");
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Position).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateSportRequestValidator : AbstractValidator<UpdateSportRequest>
{
    public UpdateSportRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(100)
            .Must(name => name.Trim().Length >= 2)
            .WithMessage("Name must be at least 2 characters.");
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.Position).GreaterThanOrEqualTo(0);
    }
}