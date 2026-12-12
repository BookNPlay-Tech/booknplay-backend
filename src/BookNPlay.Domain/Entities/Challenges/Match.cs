using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Challenges;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class Match : BaseEntity
{
    public long ChallengeId { get; set; }
    public long SquadAId { get; set; }
    public long SquadBId { get; set; }
    public long? ArenaId { get; set; }
    public long? BookingId { get; set; }
    public string? CustomLocationName { get; set; }
    public DateTimeOffset? ScheduledStartAt { get; set; }
    public DateTimeOffset? ScheduledEndAt { get; set; }
    public MatchStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}
