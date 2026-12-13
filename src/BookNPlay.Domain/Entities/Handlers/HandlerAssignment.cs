using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Handlers;

namespace BookNPlay.Domain.Entities.Handlers;

public sealed class HandlerAssignment : BaseEntity
{
    public long ArenaId { get; set; }
    public Guid HandlerUserId { get; set; }
    public HandlerAssignmentStatus Status { get; set; } = HandlerAssignmentStatus.Invited;
    public Guid InvitedBy { get; set; }
    public DateTimeOffset InvitedAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}