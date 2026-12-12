using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Bookings;

public sealed class BookingHold : BaseEntity
{
    public long BookingId { get; set; }
    public string HoldTokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? ReleasedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}