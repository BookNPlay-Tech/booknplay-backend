using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;

namespace BookNPlay.IntegrationTests.Fakes;

public sealed class FakeGoogleTokenValidator : IGoogleTokenValidator
{
    public GoogleUserInfo? User { get; set; }
    public string? LastToken { get; private set; }

    public Task<GoogleUserInfo?> ValidateIdTokenAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        LastToken = idToken;
        return Task.FromResult(User);
    }
}
