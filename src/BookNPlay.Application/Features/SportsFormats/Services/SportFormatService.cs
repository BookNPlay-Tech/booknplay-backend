using BookNPlay.Application.Common.Results;
using BookNPlay.Application.Features.SportFormats.DTOs;
using BookNPlay.Application.Features.SportFormats.Interfaces;
using BookNPlay.Application.Features.Sports.Interfaces;
using BookNPlay.Domain.Entities.Sports;

namespace BookNPlay.Application.Features.SportFormats.Services;

public sealed class SportFormatService : ISportFormatService
{
    private readonly ISportFormatRepository _formats;
    private readonly ISportRepository _sports;

    public SportFormatService(ISportFormatRepository formats, ISportRepository sports)
    {
        _formats = formats;
        _sports = sports;
    }

    public async Task<IReadOnlyList<SportFormatResponse>> GetAllAsync(long sportId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var formats = await _formats.GetAllAsync(sportId, includeInactive, cancellationToken);
        return formats.Select(ToResponse).ToList();
    }

    public async Task<ServiceResult<SportFormatResponse>> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var format = await _formats.GetByIdAsync(id, cancellationToken);
        return format is null
            ? ServiceResult<SportFormatResponse>.NotFound($"Sport format {id} was not found.")
            : ServiceResult<SportFormatResponse>.Ok(ToResponse(format));
    }

    public async Task<ServiceResult<SportFormatResponse>> CreateAsync(CreateSportFormatRequest request, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var sport = await _sports.GetByIdAsync(request.SportId, cancellationToken);
        if (sport is null)
        {
            return ServiceResult<SportFormatResponse>.NotFound($"Sport {request.SportId} was not found.");
        }

        if (!sport.IsActive)
        {
            return ServiceResult<SportFormatResponse>.BusinessRule("Cannot add a format to an inactive sport.");
        }

        var name = request.Name.Trim();
        if (await _formats.NameExistsAsync(request.SportId, name, 0, cancellationToken))
        {
            return ServiceResult<SportFormatResponse>.Conflict($"'{name}' already exists for {sport.Name}.");
        }

        var id = await _formats.CreateAsync(new SportFormat
        {
            SportId = request.SportId,
            Name = name,
            PlayersPerSide = request.PlayersPerSide,
            MinimumStarters = request.MinimumStarters,
            MaximumSubstitutes = request.MaximumSubstitutes,
            DurationMinutes = request.DurationMinutes,
            IsActive = true,
            CreatedBy = actorId
        }, cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ServiceResult<SportFormatResponse>> UpdateAsync(long id, UpdateSportFormatRequest request, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var format = await _formats.GetByIdAsync(id, cancellationToken);
        if (format is null)
        {
            return ServiceResult<SportFormatResponse>.NotFound($"Sport format {id} was not found.");
        }

        var name = request.Name.Trim();
        if (await _formats.NameExistsAsync(format.SportId, name, id, cancellationToken))
        {
            return ServiceResult<SportFormatResponse>.Conflict($"'{name}' already exists for this sport.");
        }

        if (request.IsActive && !format.IsActive)
        {
            var sport = await _sports.GetByIdAsync(format.SportId, cancellationToken);
            if (sport is null || !sport.IsActive)
            {
                return ServiceResult<SportFormatResponse>.BusinessRule("Cannot reactivate a format of an inactive sport.");
            }
        }

        format.Name = name;
        format.PlayersPerSide = request.PlayersPerSide;
        format.MinimumStarters = request.MinimumStarters;
        format.MaximumSubstitutes = request.MaximumSubstitutes;
        format.DurationMinutes = request.DurationMinutes;
        format.IsActive = request.IsActive;
        format.UpdatedBy = actorId;

        await _formats.UpdateAsync(format, cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(long id, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var format = await _formats.GetByIdAsync(id, cancellationToken);
        if (format is null)
        {
            return ServiceResult<bool>.NotFound($"Sport format {id} was not found.");
        }

        // Soft delete: courts reference formats.
        await _formats.DeactivateAsync(id, actorId, cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    private static SportFormatResponse ToResponse(SportFormat f)
        => new(f.Id, f.SportId, f.Name, f.PlayersPerSide, f.MinimumStarters, f.MaximumSubstitutes,
               f.DurationMinutes, f.IsActive, f.CreatedAt, f.UpdatedAt);
}