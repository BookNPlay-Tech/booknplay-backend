using BookNPlay.Application.Common.Results;
using BookNPlay.Application.Features.Sports.DTOs;

namespace BookNPlay.Application.Features.Sports.Interfaces;

public interface ISportService
{
    Task<IReadOnlyList<SportResponse>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken = default);
    Task<ServiceResult<SportResponse>> GetByIdAsync(long id, CancellationToken cancellationToken = default);
    Task<ServiceResult<SportResponse>> CreateAsync(CreateSportRequest request, Guid? actorId, CancellationToken cancellationToken = default);
    Task<ServiceResult<SportResponse>> UpdateAsync(long id, UpdateSportRequest request, Guid? actorId, CancellationToken cancellationToken = default);
    Task<ServiceResult<bool>> DeleteAsync(long id, Guid? actorId, CancellationToken cancellationToken = default);
}