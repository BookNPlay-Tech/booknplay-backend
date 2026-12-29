namespace BookNPlay.Infrastructure.Features.Authentication.Google.Models;

internal sealed class GoogleUserRecord
{
    public Guid UserId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string RoleCode { get; set; } = string.Empty;

    public string AccountStatus { get; set; } = string.Empty;

    public bool IsDeleted { get; set; }
}
