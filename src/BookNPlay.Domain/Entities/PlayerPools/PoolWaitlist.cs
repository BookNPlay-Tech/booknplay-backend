using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.PlayerPools;

public sealed class PoolWaitlist : BaseEntity
{
    public long PlayerPoolId { get; set; }
    public Guid UserId { get; set; }
    public int Position { get; set; }
    public string Status { get; set; } = "Waiting";
    public DateTimeOffset JoinedWaitlistAt { get; set; }
    public DateTimeOffset? PromotedAt { get; set; }
    public DateTimeOffset? ExpiredAt { get; set; }
}
