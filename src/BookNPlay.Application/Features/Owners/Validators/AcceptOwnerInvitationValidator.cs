using BookNPlay.Application.Features.Owners.DTOs;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Validators
{
    public class AcceptOwnerInvitationValidator : AbstractValidator<AcceptOwnerInvitationRequest>
    {
        public AcceptOwnerInvitationValidator()
        {
            RuleFor(x => x.Token)
                .NotEmpty()
                .WithMessage("Invitation token is required.");

            RuleFor(x => x.BusinessName)
                .NotEmpty()
                .WithMessage("Business name is required.")
                .MaximumLength(200)
                .WithMessage("Business name cannot exceed 200 characters.");

            RuleFor(x => x.TradeLicenseNumber)
                .MaximumLength(100)
                .WithMessage("Trade license number cannot exceed 100 characters.");

            RuleFor(x => x.ContactEmail)
                .MaximumLength(256)
                .EmailAddress()
                .WithMessage("Invalid email address.")
                .When(x => !string.IsNullOrWhiteSpace(x.ContactEmail));

            RuleFor(x => x.ContactPhone)
                .MaximumLength(20)
                .WithMessage("Phone number cannot exceed 20 characters.");
        }
    }
}
