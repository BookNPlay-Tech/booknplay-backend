using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Bookings;

namespace BookNPlay.Domain.Entities.Bookings;

public sealed class BookingCheckIn : BaseEntity
{
    public long BookingId { get; set; }
    public Guid CheckedInBy { get; set; }
    public CheckInMethod CheckInMethod { get; set; }
    public DateTimeOffset CheckedInAt { get; set; }
}