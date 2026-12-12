namespace BookNPlay.Domain.Entities.Payments;

public sealed class CashCollection
{
    public long PaymentTransactionId { get; set; }
    public Guid CollectedBy { get; set; }
    public string? ReceiptReference { get; set; }
    public DateTimeOffset CollectedAt { get; set; }
    public DateTimeOffset? ReversedAt { get; set; }
    public Guid? ReversedBy { get; set; }
    public string? ReversalReason { get; set; }
}
