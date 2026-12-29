using BookNPlay.Application.Features.Owners.DTOs;
using FluentValidation;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Validators
{
    public class UpdateOwnerProfileValidator:AbstractValidator<UpdateOwnerProfileRequest>
    {
        public UpdateOwnerProfileValidator()
        {
            RuleFor(x => x.BusinessName)
                 .NotEmpty()
                 .WithMessage("Business name is required.")
                 .MaximumLength(200);

            RuleFor(x => x.TradeLicenseNumber)
                .MaximumLength(100);

            RuleFor(x => x.ContactEmail)
                .MaximumLength(256)
                .EmailAddress()
                .When(x => !string.IsNullOrWhiteSpace(x.ContactEmail));

            RuleFor(x => x.ContactPhone)
                .MaximumLength(20);
        }
    }
}
