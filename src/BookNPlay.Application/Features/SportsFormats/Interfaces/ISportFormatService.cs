using BookNPlay.Application.Common.Results;
using BookNPlay.Application.Features.SportFormats.DTOs;

namespace BookNPlay.Application.Features.SportFormats.Interfaces;

public interface ISportFormatService
{
    Task<IReadOnlyList<SportFormatResponse>> GetAllAsync(long sportId, bool includeInactive, CancellationToken cancellationToken = default);
    Task<ServiceResult<SportFormatResponse>> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SportFormatResponse>> CreateAsync(CreateSportFormatRequest request, Guid? actorId, CancellationToken cancellationToken = default);
    Task<ServiceResult<SportFormatResponse>> UpdateAsync(long id, UpdateSportFormatRequest request, Guid? actorId, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteAsync(long id, Guid? actorId, CancellationToken cancellationToken = default);
}