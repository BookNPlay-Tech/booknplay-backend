namespace BookNPlay.Application.Features.Authentication.Login;

public sealed record RegistrationRequest(
    string Username,
    string Password,
    string PhoneNumber,
    string FullName,
    string City);

public sealed record CredentialsRequest(string Username, string Password);
