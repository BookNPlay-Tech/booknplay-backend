using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Teams;

public sealed class Squad : BaseEntity
{
    public long TeamId { get; set; }
    public long SportFormatId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
