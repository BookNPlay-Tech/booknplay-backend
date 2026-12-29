using BookNPlay.Domain.Entities.Owners;

namespace BookNPlay.Application.Features.Owners.Interfaces
{
    public interface IOwnerInvitationRepository
    {
        Task<OwnerInvitation?> GetPendingByNormalizedEmailAsync(string normalizedEmail);
        Task<OwnerInvitation?> GetByTokenHashAsync(string tokenHash);
        Task<long> CreateAsync(OwnerInvitation invitation);
        Task ExpireAsync(long invitationId);
        Task MarkFailedAsync(long invitationId);
        Task<bool> IsEmailRegisteredAsOwnerAsync(string normalizedEmail);
        Task<long> AcceptAsync(OwnerInvitation invitation, Guid userId, string businessName, string? tradeLicenseNumber, string? contactEmail, string? contactPhone);
    }
}
