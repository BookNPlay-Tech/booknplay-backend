namespace BookNPlay.Application.Features.Authentication.Google.DTOs;

public sealed class GoogleLinkRequest
{
    public string IdToken { get; set; } = string.Empty;
    public string ChallengeId { get; set; } = string.Empty;
}
