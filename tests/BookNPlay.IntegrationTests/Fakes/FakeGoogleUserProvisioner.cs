using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;

namespace BookNPlay.IntegrationTests.Fakes;

public sealed class FakeGoogleUserProvisioner : IGoogleUserProvisioner
{
    public GoogleLoginResult? Result { get; set; }
    public GoogleUserInfo? LastUser { get; private set; }

    public Task<GoogleLoginResult> FindOrCreateUserAsync(
        GoogleUserInfo googleUser,
        CancellationToken cancellationToken = default)
    {
        LastUser = googleUser;
        return Task.FromResult(
            Result ?? throw new InvalidOperationException("Fake provisioner result is not configured."));
    }
}
