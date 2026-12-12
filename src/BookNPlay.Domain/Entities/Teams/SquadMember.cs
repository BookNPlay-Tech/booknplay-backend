using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Teams;

public sealed class SquadMember : BaseEntity
{
    public long SquadId { get; set; }
    public long TeamMemberId { get; set; }
    public bool IsStarter { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
}
