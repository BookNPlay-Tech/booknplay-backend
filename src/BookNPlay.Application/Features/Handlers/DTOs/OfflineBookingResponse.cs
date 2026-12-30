namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record OfflineBookingResponse(
    long BookingId,
    string BookingReference,
    long ArenaId,
    long CourtId,
    long SportFormatId,
    Guid BookedById,
    string Source,
    string Status,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    decimal AmountTotal,
    string CurrencyCode,
    string CustomerName,
    string CustomerPhone,
    string? Notes);
