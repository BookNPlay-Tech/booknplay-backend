using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.PlayerPools;

namespace BookNPlay.Domain.Entities.PlayerPools;

public sealed class PlayerPool : BaseEntity
{
    public long BookingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Capacity { get; set; }
    public decimal ContributionAmount { get; set; }
    public PoolStatus Status { get; set; } = PoolStatus.Draft;
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
