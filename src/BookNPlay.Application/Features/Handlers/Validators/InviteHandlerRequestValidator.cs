using BookNPlay.Application.Features.Handlers.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Handlers.Validators;

public sealed class InviteHandlerRequestValidator : AbstractValidator<InviteHandlerRequest>
{
    public InviteHandlerRequestValidator()
    {
        RuleFor(x => x.ArenaId).GreaterThan(0);
        RuleFor(x => x.HandlerUserId).NotEmpty();
        RuleFor(x => x.InvitedBy).NotEmpty();
        RuleFor(x => x.PermissionIds)
            .NotNull();

        RuleForEach(x => x.PermissionIds)
            .GreaterThan(0)
            .When(x => x.PermissionIds is not null);
    }
}
