using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Teams;

public sealed class Team : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? LogoPath { get; set; }
    public string? City { get; set; }
    public string? Description { get; set; }
    public bool IsPublic { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
