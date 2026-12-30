using BookNPlay.Application.Features.Handlers.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Handlers.Validators;

public sealed class BlockSlotRequestValidator : AbstractValidator<BlockSlotRequest>
{
    private static readonly string[] AllowedTypes = ["Maintenance", "Private"];

    public BlockSlotRequestValidator()
    {
        RuleFor(x => x.ArenaId).GreaterThan(0);
        RuleFor(x => x.CourtId).GreaterThan(0);
        RuleFor(x => x.HandlerUserId).NotEmpty();
        RuleFor(x => x.StartAt).NotEmpty();
        RuleFor(x => x.EndAt).NotEmpty();
        RuleFor(x => x.EndAt).GreaterThan(x => x.StartAt).WithMessage("EndAt must be after StartAt.");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.BlockType)
            .NotEmpty()
            .Must(t => AllowedTypes.Contains(t, StringComparer.OrdinalIgnoreCase))
            .WithMessage("BlockType must be Maintenance or Private.");
    }
}
