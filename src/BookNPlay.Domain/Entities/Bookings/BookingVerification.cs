using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Bookings;

public sealed class BookingVerification : BaseEntity
{
    public long BookingId { get; set; }
    public long OtpVerificationId { get; set; }
    public Guid? VerifiedBy { get; set; }
    public DateTimeOffset VerifiedAt { get; set; }
}