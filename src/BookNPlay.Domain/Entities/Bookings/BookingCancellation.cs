using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Bookings;

public sealed class BookingCancellation : BaseEntity
{
    public long BookingId { get; set; }
    public Guid RequestedBy { get; set; }
    public string Reason { get; set; } = string.Empty;
    public bool IsOwnerEmergency { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
}