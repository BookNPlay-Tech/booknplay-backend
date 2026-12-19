using BookNPlay.Domain.Common;
using BookNPlay.Domain.Enums.Identity;

namespace BookNPlay.Domain.Entities.Identity;

public sealed class UserAuthProvider : AuditableEntity
{
    public Guid UserId { get; set; }
    public AuthProvider Provider { get; set; }
    public string? ProviderUserId { get; set; }
    public string? PasswordHash { get; set; }
    public User? User { get; set; }
}
