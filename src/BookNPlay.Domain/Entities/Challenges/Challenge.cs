using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Challenges;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class Challenge : BaseEntity
{
    public long ChallengerSquadId { get; set; }
    public long? TargetTeamId { get; set; }
    public ChallengeVisibility Visibility { get; set; } = ChallengeVisibility.Public;
    public DateTimeOffset? PreferredStartAt { get; set; }
    public long? PreferredArenaId { get; set; }
    public string? CustomLocationName { get; set; }
    public decimal? CustomLatitude { get; set; }
    public decimal? CustomLongitude { get; set; }
    public string? Description { get; set; }
    public ChallengeStatus Status { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public string? CancellationReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
