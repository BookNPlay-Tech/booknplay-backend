using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.Application.Features.Authentication.Login.Validators;

namespace BookNPlay.UnitTests.Features.Authentication.Login;

public sealed class AuthRequestValidatorTests
{
    private static readonly RegistrationRequestValidator RegistrationValidator = new();
    private static readonly CredentialsRequestValidator CredentialsValidator = new();

    [Fact]
    public void Registration_AcceptsValidInput()
    {
        var result = RegistrationValidator.Validate(new RegistrationRequest(
            "player_01",
            "A long test password",
            "+919876541234",
            "New Player",
            "Kochi"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Registration_RejectsInvalidFields()
    {
        var result = RegistrationValidator.Validate(new RegistrationRequest(
            "ab",
            "short",
            "12345",
            " ",
            "K"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegistrationRequest.Username));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegistrationRequest.Password));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegistrationRequest.PhoneNumber));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegistrationRequest.FullName));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(RegistrationRequest.City));
    }

    [Fact]
    public void Credentials_RejectInvalidUsernameAndPassword()
    {
        var result = CredentialsValidator.Validate(new CredentialsRequest("a", ""));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CredentialsRequest.Username));
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(CredentialsRequest.Password));
    }
}
