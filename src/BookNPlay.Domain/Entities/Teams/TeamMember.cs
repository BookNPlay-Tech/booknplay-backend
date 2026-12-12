using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Teams;

namespace BookNPlay.Domain.Entities.Teams;

public sealed class TeamMember : BaseEntity
{
    public long TeamId { get; set; }
    public Guid UserId { get; set; }
    public int TeamRoleId { get; set; }
    public MembershipStatus Status { get; set; }
    public DateTimeOffset? JoinedAt { get; set; }
    public Guid? JoinedBy { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public Guid? RemovedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
