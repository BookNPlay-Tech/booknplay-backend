using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Payments;

namespace BookNPlay.Domain.Entities.Payments;

public sealed class PaymentTransaction : BaseEntity
{
    public long? PaymentId { get; set; }
    public long? PoolContributionId { get; set; }
    public long? MatchContributionId { get; set; }
    public PaymentMethod Method { get; set; }
    public int AttemptNumber { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public PaymentAttemptStatus Status { get; set; }
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public DateTimeOffset? GatewaySignatureVerifiedAt { get; set; }
    public DateTimeOffset InitiatedAt { get; set; }
    public DateTimeOffset? CapturedAt { get; set; }
    public DateTimeOffset? FailedAt { get; set; }
    public string? FailureReason { get; set; }
}
