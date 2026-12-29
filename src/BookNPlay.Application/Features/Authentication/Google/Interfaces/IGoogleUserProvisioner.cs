using BookNPlay.Application.Features.Authentication.Google.DTOs;

namespace BookNPlay.Application.Features.Authentication.Google.Interfaces;

public interface IGoogleUserProvisioner
{
    Task<GoogleLoginResult> FindOrCreateUserAsync(GoogleUserInfo googleUser, CancellationToken cancellationToken = default);
}
