using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Sports;

public sealed class SportFormat : BaseEntity
{
    public long SportId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int PlayersPerSide { get; set; }
    public int MinimumStarters { get; set; }
    public int MaximumSubstitutes { get; set; }
    public int? DurationMinutes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}