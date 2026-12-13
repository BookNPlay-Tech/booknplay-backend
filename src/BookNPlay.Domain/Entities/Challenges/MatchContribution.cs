using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.PlayerPools;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class MatchContribution : BaseEntity
{
    public long MatchId { get; set; }
    public long TeamId { get; set; }
    public decimal AmountDue { get; set; }
    public decimal AmountPaid { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public ContributionStatus Status { get; set; }
}
