namespace BookNPlay.Domain.Entities.Handlers;

public sealed class HandlerPermission
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}