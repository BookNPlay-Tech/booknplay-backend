using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Facilities;

public sealed class Facility : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}