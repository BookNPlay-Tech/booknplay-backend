using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Payments;

namespace BookNPlay.Domain.Entities.Payments;

public sealed class Payment : BaseEntity
{
    public long BookingId { get; set; }
    public Guid PayerId { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}
