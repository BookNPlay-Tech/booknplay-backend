using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Challenges;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class ChallengeProposal : BaseEntity
{
    public long ChallengeId { get; set; }
    public long ProposingTeamId { get; set; }
    public long ProposingSquadId { get; set; }
    public Guid ProposedBy { get; set; }
    public long? ArenaId { get; set; }
    public string? CustomLocationName { get; set; }
    public DateTimeOffset ProposedStartAt { get; set; }
    public DateTimeOffset? ProposedEndAt { get; set; }
    public decimal? CostPerTeam { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public string? Notes { get; set; }
    public ProposalStatus Status { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
