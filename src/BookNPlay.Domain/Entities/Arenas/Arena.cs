using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Arenas;

namespace BookNPlay.Domain.Entities.Arenas;

public sealed class Arena : BaseEntity
{
    public long OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string AddressLine1 { get; set; } = string.Empty;
    public string? AddressLine2 { get; set; }
    public string? Area { get; set; }
    public string City { get; set; } = string.Empty;
    public string? Emirate { get; set; }
    public string CountryCode { get; set; } = "IN";
    public string? PostalCode { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string TimezoneId { get; set; } = "Asia/Kolkata";
    public ArenaApprovalStatus ApprovalStatus { get; set; } = ArenaApprovalStatus.Pending;
    public DateTimeOffset? ApprovedAt { get; set; }
    public Guid? ApprovedBy { get; set; }
    public DateTimeOffset? RejectedAt { get; set; }
    public Guid? RejectedBy { get; set; }
    public string? RejectionReason { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}