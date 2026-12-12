using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Courts;

public sealed class CourtPricing : BaseEntity
{
    public long CourtId { get; set; }
    public long? SportFormatId { get; set; }
    public short? DayOfWeek { get; set; }
    public TimeOnly? StartTime { get; set; }
    public TimeOnly? EndTime { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }
    public decimal PricePerSlot { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public int Priority { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}