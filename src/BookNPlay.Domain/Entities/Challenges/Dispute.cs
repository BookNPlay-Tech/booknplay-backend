using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Challenges;

namespace BookNPlay.Domain.Entities.Challenges;

public sealed class Dispute : BaseEntity
{
    public Guid RaisedBy { get; set; }
    public long? MatchId { get; set; }
    public long? BookingId { get; set; }
    public long? PlayerPoolId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DisputeStatus Status { get; set; } = DisputeStatus.Open;
    public Guid? AssignedTo { get; set; }
    public string? Resolution { get; set; }
    public Guid? ResolvedBy { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
