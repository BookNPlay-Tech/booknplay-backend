using BookNPlay.Domain.Common;

namespace BookNPlay.Domain.Entities.Payments;

public sealed class PaymentWebhook : BaseEntity
{
    public string Provider { get; set; } = "Razorpay";
    public string ProviderEventId { get; set; } = string.Empty;
    public long? PaymentTransactionId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string RawPayload { get; set; } = string.Empty;
    public bool SignatureValid { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    public string? ProcessingError { get; set; }
}
