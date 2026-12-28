using BookNPlay.Application.Features.Authentication.Google.DTOs;

namespace BookNPlay.Application.Features.Authentication.Google.Interfaces;

public interface IGoogleAccountLinker
{
    Task<GoogleLinkResult> LinkAsync(
        Guid userId,
        string challengeId,
        GoogleUserInfo googleUser,
        CancellationToken cancellationToken = default);
}
