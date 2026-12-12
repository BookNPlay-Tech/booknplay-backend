using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Courts;

public sealed class CourtBlockedSlot : BaseEntity
{
    public long CourtId { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Guid CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}