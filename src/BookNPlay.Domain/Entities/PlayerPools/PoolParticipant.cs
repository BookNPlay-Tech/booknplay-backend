using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.PlayerPools;

namespace BookNPlay.Domain.Entities.PlayerPools;

public sealed class PoolParticipant : BaseEntity
{
    public long PlayerPoolId { get; set; }
    public Guid UserId { get; set; }
    public PoolParticipantStatus Status { get; set; }
    public DateTimeOffset? JoinedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? AttendanceMarkedAt { get; set; }
    public Guid? AttendanceMarkedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
