using System.Text.RegularExpressions;
using FluentValidation;

namespace BookNPlay.Application.Features.Authentication.Login.Validators;

public sealed class RegistrationRequestValidator : AbstractValidator<RegistrationRequest>
{
    private static readonly Regex UsernamePattern = new(
        @"^[a-zA-Z0-9_.-]{3,40}$",
        RegexOptions.Compiled);

    private static readonly Regex PhonePattern = new(
        @"^\+91[6-9][0-9]{9}$",
        RegexOptions.Compiled);

    public RegistrationRequestValidator()
    {
        RuleFor(request => request.FullName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Full name is required.")
            .Must(value => value.Trim().Length is >= 2 and <= 100)
            .WithMessage("Full name must be between 2 and 100 characters.");

        RuleFor(request => request.Username)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Username is required.")
            .Must(value => UsernamePattern.IsMatch(value.Trim()))
            .WithMessage("Use 3–40 letters, numbers, dots, underscores or hyphens for your username.");

        RuleFor(request => request.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Password is required.")
            .Must(value => !string.IsNullOrWhiteSpace(value) &&
                value.Length is >= 12 and <= 128)
            .WithMessage("Password must be between 12 and 128 characters.");

        RuleFor(request => request.PhoneNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Phone number is required.")
            .Must(value => PhonePattern.IsMatch(value.Trim()))
            .WithMessage("Phone number must be a valid Indian mobile number in +91XXXXXXXXXX format.");

        RuleFor(request => request.City)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("City is required.")
            .Must(value => value.Trim().Length is >= 2 and <= 100)
            .WithMessage("City must be between 2 and 100 characters.");
    }
}

public sealed class CredentialsRequestValidator : AbstractValidator<CredentialsRequest>
{
    private static readonly Regex UsernamePattern = new(
        @"^[a-zA-Z0-9_.-]{3,40}$",
        RegexOptions.Compiled);

    public CredentialsRequestValidator()
    {
        RuleFor(request => request.Username)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Username is required.")
            .Must(value => UsernamePattern.IsMatch(value.Trim()))
            .WithMessage("Use 3–40 letters, numbers, dots, underscores or hyphens for your username.");

        RuleFor(request => request.Password)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MaximumLength(128)
            .WithMessage("Password must be 128 characters or fewer.");
    }
}
