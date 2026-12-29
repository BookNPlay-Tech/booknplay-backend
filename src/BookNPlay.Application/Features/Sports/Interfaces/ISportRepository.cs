using BookNPlay.Domain.Entities.Sports;

namespace BookNPlay.Application.Features.Sports.Interfaces;

public interface ISportRepository
{
    Task<IReadOnlyList<Sport>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken = default);
    Task<Sport?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(string name, long excludeId, CancellationToken cancellationToken = default);
    Task<long> CreateAsync(Sport sport, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(Sport sport, CancellationToken cancellationToken = default);
    Task<bool> DeactivateAsync(long id, Guid? updatedBy, CancellationToken cancellationToken = default);
    Task<int> CountActiveFormatsAsync(long sportId, CancellationToken cancellationToken = default);
}