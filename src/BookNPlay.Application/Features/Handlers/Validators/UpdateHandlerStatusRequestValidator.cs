using BookNPlay.Application.Features.Handlers.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Handlers.Validators;

public sealed class UpdateHandlerStatusRequestValidator : AbstractValidator<UpdateHandlerStatusRequest>
{
    private static readonly string[] AllowedStatuses = ["Invited", "Active", "Suspended", "Revoked"];

    public UpdateHandlerStatusRequestValidator()
    {
        RuleFor(x => x.ActorUserId).NotEmpty();
        RuleFor(x => x.Status)
            .NotEmpty()
            .Must(s => AllowedStatuses.Contains(s, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Status must be Invited, Active, Suspended, or Revoked.");
    }
}
