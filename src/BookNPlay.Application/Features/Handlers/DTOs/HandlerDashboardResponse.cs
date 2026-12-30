namespace BookNPlay.Application.Features.Handlers.DTOs;

public sealed record HandlerDashboardResponse(
    long ArenaId,
    DateOnly Date,
    int TodayBookingsCount,
    int BlockedSlotsCount,
    int ActiveHandlersCount);
