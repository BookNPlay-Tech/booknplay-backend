namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record CreateOfflineBookingRequest(
    long ArenaId,
    long CourtId,
    Guid HandlerUserId,
    long SportFormatId,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    string CustomerName,
    string CustomerPhone,
    string? Notes,
    decimal AmountTotal,
    string CurrencyCode = "INR");
