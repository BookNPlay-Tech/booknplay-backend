using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Owners;

namespace BookNPlay.Domain.Entities.Owners;

public sealed class OwnerInvitation : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string? BusinessName { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public OwnerInvitationStatus Status { get; set; } = OwnerInvitationStatus.Pending;
    public Guid InvitedBy { get; set; }
    public DateTimeOffset InvitedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? AcceptedAt { get; set; }
    public Guid? AcceptedByUserId { get; set; }
    public long? TurfOwnerId { get; set; }
}
