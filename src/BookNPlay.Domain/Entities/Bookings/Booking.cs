using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Bookings;

namespace BookNPlay.Domain.Entities.Bookings;

public sealed class Booking : BaseEntity
{
    public string BookingReference { get; set; } = string.Empty;
    public long CourtId { get; set; }
    public long SportFormatId { get; set; }
    public Guid BookedById { get; set; }
    public BookingSource Source { get; set; } = BookingSource.Online;
    public BookingPaymentOption PaymentOption { get; set; }
    public DateTimeOffset StartAt { get; set; }
    public DateTimeOffset EndAt { get; set; }
    public decimal AmountTotal { get; set; }
    public decimal AmountAdvanceRequired { get; set; }
    public string CurrencyCode { get; set; } = "INR";
    public BookingStatus Status { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
    public DateTimeOffset? NoShowMarkedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public long RowVersion { get; set; } = 1;
}