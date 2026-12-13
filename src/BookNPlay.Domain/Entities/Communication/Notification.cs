using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Communication;

namespace BookNPlay.Domain.Entities.Communication;

public sealed class Notification : BaseEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string NotificationType { get; set; } = string.Empty;
    public string? ActionUrl { get; set; }
    public NotificationStatus Status { get; set; } = NotificationStatus.Unread;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReadAt { get; set; }
}
