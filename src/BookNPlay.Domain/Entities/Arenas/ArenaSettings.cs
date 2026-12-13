namespace BookNPlay.Domain.Entities.Arenas;

public sealed class ArenaSettings
{
    public long ArenaId { get; set; }
    public string DefaultCurrency { get; set; } = "INR";
    public int DefaultSlotDurationMinutes { get; set; } = 60;
    public int DefaultHoldMinutes { get; set; } = 10;
    public int CancellationCutoffHours { get; set; } = 5;
    public bool AllowCash { get; set; }
    public bool AllowFullOnline { get; set; } = true;
    public bool AllowAdvanceCashBalance { get; set; }
    public decimal? MinimumAdvanceAmount { get; set; }
    public decimal? MinimumAdvancePercent { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}