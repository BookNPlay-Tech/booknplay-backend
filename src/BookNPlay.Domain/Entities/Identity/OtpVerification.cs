using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Identity;

namespace BookNPlay.Domain.Entities.Identity;

public sealed class OtpVerification : BaseEntity
{
    public Guid? UserId { get; set; }
    public long? BookingId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public OtpPurpose Purpose { get; set; }
    public string OtpHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? VerifiedAt { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset? ResendAvailableAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}