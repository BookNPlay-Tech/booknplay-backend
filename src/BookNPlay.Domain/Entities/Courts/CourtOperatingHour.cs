using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Courts;

public sealed class CourtOperatingHour : BaseEntity
{
    public long CourtId { get; set; }
    public short DayOfWeek { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
    public bool IsClosed { get; set; }
}