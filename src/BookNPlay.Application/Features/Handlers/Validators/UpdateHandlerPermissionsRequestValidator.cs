using BookNPlay.Application.Features.Handlers.DTOs;
using FluentValidation;

namespace BookNPlay.Application.Features.Handlers.Validators;

public sealed class UpdateHandlerPermissionsRequestValidator : AbstractValidator<UpdateHandlerPermissionsRequest>
{
    public UpdateHandlerPermissionsRequestValidator()
    {
        RuleFor(x => x.GrantedBy).NotEmpty();
        RuleFor(x => x.PermissionIds).NotNull();
        RuleForEach(x => x.PermissionIds)
            .GreaterThan(0)
            .When(x => x.PermissionIds is not null);
    }
}
