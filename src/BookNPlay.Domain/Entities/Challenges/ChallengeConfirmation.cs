using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class ChallengeConfirmation : BaseEntity
{
    public long ChallengeId { get; set; }
    public long TeamId { get; set; }
    public long SquadId { get; set; }
    public Guid ConfirmedBy { get; set; }
    public DateTimeOffset ConfirmedAt { get; set; }
}
