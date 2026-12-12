using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Identity;

public sealed class ExternalLogin : BaseEntity
{
    public Guid UserId { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string ProviderSubject { get; set; } = string.Empty;
    public string? ProviderEmail { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}