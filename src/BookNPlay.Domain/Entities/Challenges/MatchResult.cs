using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class MatchResult : BaseEntity
{
    public long MatchId { get; set; }
    public Guid SubmittedBy { get; set; }
    public int SquadAScore { get; set; }
    public int SquadBScore { get; set; }
    public string? Remarks { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public Guid? ConfirmedBy { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
}
