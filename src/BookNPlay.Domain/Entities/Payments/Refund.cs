using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Payments;

namespace BookNPlay.Domain.Entities.Payments;

public sealed class Refund : BaseEntity
{
    public long PaymentTransactionId { get; set; }
    public string? GatewayRefundId { get; set; }
    public decimal Amount { get; set; }
    public RefundStatus Status { get; set; } = RefundStatus.Pending;
    public string? Reason { get; set; }
    public DateTimeOffset RequestedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public Guid? CompletedBy { get; set; }
}
