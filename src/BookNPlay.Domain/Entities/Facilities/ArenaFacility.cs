namespace BookNPlay.Domain.Entities.Facilities;

public sealed class ArenaFacility
{
    public long ArenaId { get; set; }
    public long FacilityId { get; set; }
    public string? Description { get; set; }
}