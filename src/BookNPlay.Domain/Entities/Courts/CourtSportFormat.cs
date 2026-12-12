namespace BookNPlay.Domain.Entities.Courts;

public sealed class CourtSportFormat
{
    public long CourtId { get; set; }
    public long SportFormatId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}