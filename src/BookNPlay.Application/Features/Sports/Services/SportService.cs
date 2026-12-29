using BookNPlay.Application.Common.Results;
using BookNPlay.Application.Features.Sports.DTOs;
using BookNPlay.Application.Features.Sports.Interfaces;
using BookNPlay.Domain.Entities.Sports;

namespace BookNPlay.Application.Features.Sports.Services;

public sealed class SportService : ISportService
{
    private readonly ISportRepository _sports;

    public SportService(ISportRepository sports)
    {
        _sports = sports;
    }

    public async Task<IReadOnlyList<SportResponse>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        var sports = await _sports.GetAllAsync(includeInactive, cancellationToken);
        return sports.Select(ToResponse).ToList();
    }

    public async Task<ServiceResult<SportResponse>> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var sport = await _sports.GetByIdAsync(id, cancellationToken);
        return sport is null
            ? ServiceResult<SportResponse>.NotFound($"Sport {id} was not found.")
            : ServiceResult<SportResponse>.Ok(ToResponse(sport));
    }

    public async Task<ServiceResult<SportResponse>> CreateAsync(CreateSportRequest request, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();

        if (await _sports.NameExistsAsync(name, 0, cancellationToken))
        {
            return ServiceResult<SportResponse>.Conflict($"A sport named '{name}' already exists.");
        }

        var id = await _sports.CreateAsync(new Sport
        {
            Name = name,
            Description = request.Description?.Trim(),
            Position = request.Position,
            IsActive = true,
            CreatedBy = actorId
        }, cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ServiceResult<SportResponse>> UpdateAsync(long id, UpdateSportRequest request, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var sport = await _sports.GetByIdAsync(id, cancellationToken);
        if (sport is null)
        {
            return ServiceResult<SportResponse>.NotFound($"Sport {id} was not found.");
        }

        var name = request.Name.Trim();
        if (await _sports.NameExistsAsync(name, id, cancellationToken))
        {
            return ServiceResult<SportResponse>.Conflict($"A sport named '{name}' already exists.");
        }

        if (sport.IsActive && !request.IsActive
            && await _sports.CountActiveFormatsAsync(id, cancellationToken) > 0)
        {
            return ServiceResult<SportResponse>.BusinessRule(
                "Deactivate this sport's active formats before deactivating the sport.");
        }

        sport.Name = name;
        sport.Description = request.Description?.Trim();
        sport.Position = request.Position;
        sport.IsActive = request.IsActive;
        sport.UpdatedBy = actorId;

        await _sports.UpdateAsync(sport, cancellationToken);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task<ServiceResult<bool>> DeleteAsync(long id, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var sport = await _sports.GetByIdAsync(id, cancellationToken);
        if (sport is null)
        {
            return ServiceResult<bool>.NotFound($"Sport {id} was not found.");
        }

        if (await _sports.CountActiveFormatsAsync(id, cancellationToken) > 0)
        {
            return ServiceResult<bool>.BusinessRule("Cannot delete a sport that still has active formats.");
        }

        // Soft delete: courts and squads may still reference this sport.
        await _sports.DeactivateAsync(id, actorId, cancellationToken);
        return ServiceResult<bool>.Ok(true);
    }

    private static SportResponse ToResponse(Sport s)
        => new(s.Id, s.Name, s.Description, s.IsActive, s.Position, s.CreatedAt, s.UpdatedAt);
}