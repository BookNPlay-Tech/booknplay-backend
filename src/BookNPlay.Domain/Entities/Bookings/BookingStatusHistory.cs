using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Bookings;

namespace BookNPlay.Domain.Entities.Bookings;

public sealed class BookingStatusHistory : BaseEntity
{
    public long BookingId { get; set; }
    public BookingStatus? PreviousStatus { get; set; }
    public BookingStatus NewStatus { get; set; }
    public DateTimeOffset ChangedAt { get; set; }
    public Guid? ChangedBy { get; set; }
    public string? Reason { get; set; }
}