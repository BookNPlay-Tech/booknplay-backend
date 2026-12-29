namespace BookNPlay.Application.Features.Users.Profile.DTOs;

public sealed class UserProfileDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTimeOffset? PhoneVerifiedAt { get; set; }
    public string? ProfileImagePath { get; set; }
    public string? City { get; set; }
    public string CountryCode { get; set; } = string.Empty;
    public DateOnly? DateOfBirth { get; set; }
    public string? Bio { get; set; }
    public string? PreferredLanguage { get; set; }
    public string? PreferredCity { get; set; }
}