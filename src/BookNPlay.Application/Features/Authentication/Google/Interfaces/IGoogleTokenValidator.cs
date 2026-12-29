using BookNPlay.Application.Features.Authentication.Google.DTOs;

namespace BookNPlay.Application.Features.Authentication.Google.Interfaces;

public interface IGoogleTokenValidator
{
    Task<GoogleUserInfo?> ValidateIdTokenAsync(string idToken, CancellationToken cancellationToken = default);
}
