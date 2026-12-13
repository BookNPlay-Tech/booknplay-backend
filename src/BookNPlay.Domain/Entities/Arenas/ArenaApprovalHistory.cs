using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Arenas;

namespace BookNPlay.Domain.Entities.Arenas;

public sealed class ArenaApprovalHistory : BaseEntity
{
    public long ArenaId { get; set; }
    public ArenaApprovalStatus? PreviousStatus { get; set; }
    public ArenaApprovalStatus NewStatus { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public Guid? ChangedBy { get; set; }
    public string? Reason { get; set; }
}