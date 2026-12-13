namespace BookNPlay.Domain.Entities.Identity;

public sealed class UserProfile
{
    public Guid UserId { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Bio { get; set; }
    public string? PreferredLanguage { get; set; }
    public string? PreferredCity { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}