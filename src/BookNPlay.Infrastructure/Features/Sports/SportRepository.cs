using BookNPlay.Application.Features.Sports.Interfaces;
using BookNPlay.Domain.Entities.Sports;
using BookNPlay.Infrastructure.Database;
using Dapper;

namespace BookNPlay.Infrastructure.Features.Sports;

public sealed class SportRepository : ISportRepository
{
    // snake_case columns are aliased to the PascalCase properties Dapper maps by name.
    private const string Columns = """
        id AS Id, name AS Name, description AS Description, is_active AS IsActive,
        "position" AS Position, created_at AS CreatedAt, created_by AS CreatedBy,
        updated_at AS UpdatedAt, updated_by AS UpdatedBy
        """;

    private readonly IDbConnectionFactory _connectionFactory;

    public SportRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<Sport>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        var sql = $"""
            SELECT {Columns}
            FROM sports
            WHERE (@IncludeInactive OR is_active)
            ORDER BY "position", name;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var rows = await connection.QueryAsync<Sport>(
            new CommandDefinition(sql, new { IncludeInactive = includeInactive }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<Sport?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var sql = $"SELECT {Columns} FROM sports WHERE id = @Id;";

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.QuerySingleOrDefaultAsync<Sport>(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
    }

    public async Task<bool> NameExistsAsync(string name, long excludeId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM sports
                WHERE lower(name) = lower(@Name) AND id <> @ExcludeId
            );
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(
            new CommandDefinition(sql, new { Name = name, ExcludeId = excludeId }, cancellationToken: cancellationToken));
    }

    public async Task<long> CreateAsync(Sport sport, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO sports (name, description, "position", is_active, created_by)
            VALUES (@Name, @Description, @Position, @IsActive, @CreatedBy)
            RETURNING id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(sql, sport, cancellationToken: cancellationToken));
    }

    public async Task<bool> UpdateAsync(Sport sport, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE sports
            SET name = @Name,
                description = @Description,
                "position" = @Position,
                is_active = @IsActive,
                updated_at = NOW(),
                updated_by = @UpdatedBy
            WHERE id = @Id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(sql, sport, cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<bool> DeactivateAsync(long id, Guid? updatedBy, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE sports
            SET is_active = FALSE, updated_at = NOW(), updated_by = @UpdatedBy
            WHERE id = @Id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var affected = await connection.ExecuteAsync(
            new CommandDefinition(sql, new { Id = id, UpdatedBy = updatedBy }, cancellationToken: cancellationToken));
        return affected > 0;
    }

    public async Task<int> CountActiveFormatsAsync(long sportId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT COUNT(*) FROM sport_formats
            WHERE sport_id = @SportId AND is_active;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(
            new CommandDefinition(sql, new { SportId = sportId }, cancellationToken: cancellationToken));
    }
}