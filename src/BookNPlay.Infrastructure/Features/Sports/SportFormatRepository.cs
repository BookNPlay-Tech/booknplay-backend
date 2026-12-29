using BookNPlay.Application.Features.SportFormats.Interfaces;
using BookNPlay.Domain.Entities.Sports;
using BookNPlay.Infrastructure.Database;
using Dapper;

namespace BookNPlay.Infrastructure.Features.SportFormats;

public sealed class SportFormatRepository : ISportFormatRepository
{
    private const string Columns = """
        id AS Id, sport_id AS SportId, name AS Name, players_per_side AS PlayersPerSide,
        minimum_starters AS MinimumStarters, maximum_substitutes AS MaximumSubstitutes,
        duration_minutes AS DurationMinutes, is_active AS IsActive, created_at AS CreatedAt,
        created_by AS CreatedBy, updated_at AS UpdatedAt, updated_by AS UpdatedBy
        """;

    private readonly IDbConnectionFactory _connectionFactory;

    public SportFormatRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<SportFormat>> GetAllAsync(long sportId, bool includeInactive, CancellationToken cancellationToken = default)
    {
        var sql = $"""
            SELECT {Columns}
            FROM sport_formats
            WHERE (@SportId = 0 OR sport_id = @SportId)
              AND (@IncludeInactive OR is_active)
            ORDER BY sport_id, players_per_side, name;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var rows = await connection.QueryAsync<SportFormat>(
            new CommandDefinition(sql, new { SportId = sportId, IncludeInactive = includeInactive }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<SportFormat?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT {Columns} FROM sport_formats WHERE id = @Id;";

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<SportFormat>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<bool> NameExistsAsync(long sportId, string name, long excludeId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM sport_formats
                WHERE sport_id = @SportId AND lower(name) = lower(@Name) AND id <> @ExcludeId
            );
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(sql, new { SportId = sportId, Name = name, ExcludeId = excludeId }, cancellationToken: cancellationToken));
    }

    public async Task<long> CreateAsync(SportFormat format, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO sport_formats
                (sport_id, name, players_per_side, minimum_starters, maximum_substitutes,
                 duration_minutes, is_active, created_by)
            VALUES
                (@SportId, @Name, @PlayersPerSide, @MinimumStarters, @MaximumSubstitutes,
                 @DurationMinutes, @IsActive, @CreatedBy)
            RETURNING id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(sql, format, cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateAsync(SportFormat format, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE sport_formats
            SET name = @Name,
                players_per_side = @PlayersPerSide,
                minimum_starters = @MinimumStarters,
                maximum_substitutes = @MaximumSubstitutes,
                duration_minutes = @DurationMinutes,
                is_active = @IsActive,
                updated_at = NOW(),
                updated_by = @UpdatedBy
            WHERE id = @Id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(sql, format, cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeactivateAsync(long id, Guid? updatedBy, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE sport_formats
            SET is_active = FALSE, updated_at = NOW(), updated_by = @UpdatedBy
            WHERE id = @Id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Id = id, UpdatedBy = updatedBy }, cancellationToken: cancellationToken));
        return affected > 0;
    }
}