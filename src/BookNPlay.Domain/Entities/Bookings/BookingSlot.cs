using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Bookings;

namespace BookNPlay.Domain.Entities.Bookings;

public sealed class BookingSlot : BaseEntity
{
    public long BookingId { get; set; }
    public long CourtId { get; set; }
    public DateTimeOffset SlotStartAt { get; set; }
    public DateTimeOffset SlotEndAt { get; set; }
    public AllocationStatus AllocationStatus { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
}