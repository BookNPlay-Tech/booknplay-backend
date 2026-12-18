namespace BookNPlay.Infrastructure.Features.Authentication.Google.Models;

internal sealed class GoogleLinkChallengeRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string ProviderUserId { get; set; } = string.Empty;
    public string? ProviderEmail { get; set; }
    public bool IsExpired { get; set; }
    public bool IsConsumed { get; set; }
}
