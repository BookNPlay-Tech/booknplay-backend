using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Arenas;

public sealed class ArenaImage : BaseEntity
{
    public long ArenaId { get; set; }
    public string StoragePath { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
    public bool IsCover { get; set; }
    public Guid? UploadedBy { get; set; }
    public DateTimeOffset UploadedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}