using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Communication;

public sealed class ChatGroup : BaseEntity
{
    public long? PlayerPoolId { get; set; }
    public long? TeamId { get; set; }
    public long? ChallengeId { get; set; }
    public long? MatchId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public bool IsActive { get; set; } = true;
}
