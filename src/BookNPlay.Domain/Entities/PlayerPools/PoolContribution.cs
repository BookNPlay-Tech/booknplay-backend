using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.PlayerPools;

namespace BookNPlay.Domain.Entities.PlayerPools;

public sealed class PoolContribution : BaseEntity
{
    public long PoolParticipantId { get; set; }
    public decimal AmountDue { get; set; }
    public decimal AmountPaid { get; set; }
    public ContributionStatus Status { get; set; }
    public DateTimeOffset? DueAt { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
