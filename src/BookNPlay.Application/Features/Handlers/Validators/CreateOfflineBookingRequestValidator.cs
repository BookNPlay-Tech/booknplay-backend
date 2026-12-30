using BookNPlay.Application.Features.Handlers.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Handlers.Validators;

public sealed class CreateOfflineBookingRequestValidator : AbstractValidator<CreateOfflineBookingRequest>
{
    public CreateOfflineBookingRequestValidator()
    {
        RuleFor(x => x.ArenaId).GreaterThan(0);
        RuleFor(x => x.CourtId).GreaterThan(0);
        RuleFor(x => x.HandlerUserId).NotEmpty();
        RuleFor(x => x.SportFormatId).GreaterThan(0);
        RuleFor(x => x.StartAt).NotEmpty();
        RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt);
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CustomerPhone).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Notes).MaximumLength(500);
        RuleFor(x => x.AmountTotal).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
    }
}
