using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Identity;

public sealed class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public long? ReplacedByTokenId { get; set; }
    public DateTimeOffset? ReuseDetectedAt { get; set; }
    public string? CreatedIp { get; set; }
}