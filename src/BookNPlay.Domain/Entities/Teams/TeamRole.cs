namespace BookNPlay.Domain.Entities.Teams;

public sealed class TeamRole
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
