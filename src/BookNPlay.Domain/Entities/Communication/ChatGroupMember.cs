namespace BookNPlay.Domain.Entities.Communication;

public sealed class ChatGroupMember
{
    public long ChatGroupId { get; set; }
    public Guid UserId { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
    public DateTimeOffset? LeftAt { get; set; }
}
