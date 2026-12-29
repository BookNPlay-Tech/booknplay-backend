using BookNPlay.Domain.Enums.Identity;

namespace BookNPlay.Domain.Entities.Identity;

public sealed class User
{
    public Guid Id { get; set; }
    public int RoleId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? NormalizedUserName { get; set; }
    public string? Email { get; set; }
    public string? NormalizedEmail { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTimeOffset? PhoneVerifiedAt { get; set; }
    public string? ProfileImagePath { get; set; }
	public string? ProfileImagePublicId { get; set; }
    public string? City { get; set; }
    public string CountryCode { get; set; } = "IN";
    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;
    public DateTimeOffset? LastLoginAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}