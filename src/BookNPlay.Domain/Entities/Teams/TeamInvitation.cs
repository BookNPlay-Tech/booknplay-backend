using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Teams;

namespace BookNPlay.Domain.Entities.Teams;

public sealed class TeamInvitation : BaseEntity
{
    public long TeamId { get; set; }
    public Guid InvitedBy { get; set; }
    public Guid? InviteeUserId { get; set; }
    public string? InviteePhone { get; set; }
    public string? TokenHash { get; set; }
    public InvitationStatus Status { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset InvitedAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
}
