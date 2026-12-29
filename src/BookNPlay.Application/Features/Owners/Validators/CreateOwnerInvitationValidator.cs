using BookNPlay.Application.Features.Owners.DTOs;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Validators
{
    public class CreateOwnerInvitationValidator : AbstractValidator<CreateOwnerInvitationRequest>
    {
        public CreateOwnerInvitationValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty()
                .WithMessage("Email is required.")
                .EmailAddress()
                .WithMessage("Invalid email address.")
                .MaximumLength(256)
                .WithMessage("Email cannot exceed 256 characters.");

            RuleFor(x => x.BusinessName)
                .MaximumLength(200)
                .WithMessage("Business name cannot exceed 200 characters.");

            RuleFor(x => x.ExpiresInHours)
                .InclusiveBetween(1, 168)
                .When(x => x.ExpiresInHours.HasValue)
                .WithMessage("Expiry must be between 1 and 168 hours.");
        }
    }
}
