using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Owners;

namespace BookNPlay.Domain.Entities.Owners;

public sealed class TurfOwner : BaseEntity
{
    public Guid UserId { get; set; }
    public string BusinessName { get; set; } = string.Empty;
    public string? TradeLicenseNumber { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public TurfOwnerStatus Status { get; set; } = TurfOwnerStatus.Pending;
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public Guid? ReviewedBy { get; set; }
    public string? RejectionReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
}