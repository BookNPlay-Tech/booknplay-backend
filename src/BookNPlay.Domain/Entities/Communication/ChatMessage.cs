using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Communication;

public sealed class ChatMessage : BaseEntity
{
    public long ChatGroupId { get; set; }
    public Guid SenderId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTimeOffset SentAt { get; set; }
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
