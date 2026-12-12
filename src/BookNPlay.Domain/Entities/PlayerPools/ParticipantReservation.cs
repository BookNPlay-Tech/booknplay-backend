using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.PlayerPools;

public sealed class ParticipantReservation : BaseEntity
{
    public long PlayerPoolId { get; set; }
    public Guid UserId { get; set; }
    public string HoldTokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
