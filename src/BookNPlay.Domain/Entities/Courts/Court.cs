using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Courts;

public sealed class Court : BaseEntity
{
    public long ArenaId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? CourtType { get; set; }
    public int SlotDurationMinutes { get; set; } = 60;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}