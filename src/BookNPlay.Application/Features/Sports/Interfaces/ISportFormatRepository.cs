using BookNPlay.Domain.Entities.Sports;

namespace BookNPlay.Application.Features.SportFormats.Interfaces;

public interface ISportFormatRepository
{
    /// <param name="sportId">0 returns formats of all sports.</param>
    Task<IReadOnlyList<SportFormat>> GetAllAsync(long sportId, bool includeInactive, CancellationToken cancellationToken = default);
    Task<SportFormat?> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<bool> NameExistsAsync(long sportId, string name, long excludeId, CancellationToken cancellationToken = default);
    Task<long> CreateAsync(SportFormat format, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(SportFormat format, CancellationToken cancellationToken = default);
    Task<bool> DeactivateAsync(long id, Guid? updatedBy, CancellationToken cancellationToken = default);
}