using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Challenges;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class MatchParticipant : BaseEntity
{
    public long MatchId { get; set; }
    public Guid UserId { get; set; }
    public long SquadId { get; set; }
    public AttendanceStatus AttendanceStatus { get; set; } = AttendanceStatus.Pending;
    public DateTimeOffset? ConfirmedAt { get; set; }
}
