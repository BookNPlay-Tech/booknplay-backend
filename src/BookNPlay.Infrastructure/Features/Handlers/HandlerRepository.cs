using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Infrastructure.Database;
using Dapper;

namespace BookNPlay.Infrastructure.Features.Handlers;

public sealed class HandlerRepository : IHandlerRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public HandlerRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<HandlerAssignmentResponse?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, arena_id AS ArenaId, handler_user_id AS HandlerUserId, status,
                   invited_at AS InvitedAt, accepted_at AS AcceptedAt, revoked_at AS RevokedAt
            FROM handler_assignments
            WHERE id = @Id
            LIMIT 1;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<AssignmentRow>(new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));
        if (row is null)
        {
            return null;
        }

        var permissions = await GetPermissionsForAssignmentsAsync(connection, new[] { row.Id }, cancellationToken);
        return Map(row, permissions);
    }

    public async Task<IReadOnlyList<HandlerAssignmentResponse>> GetByArenaIdAsync(long arenaId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, arena_id AS ArenaId, handler_user_id AS HandlerUserId, status,
                   invited_at AS InvitedAt, accepted_at AS AcceptedAt, revoked_at AS RevokedAt
            FROM handler_assignments
            WHERE arena_id = @ArenaId
            ORDER BY id DESC;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var rows = (await connection.QueryAsync<AssignmentRow>(new CommandDefinition(sql, new { ArenaId = arenaId }, cancellationToken: cancellationToken))).ToList();
        if (rows.Count == 0)
        {
            return Array.Empty<HandlerAssignmentResponse>();
        }

        var permissions = await GetPermissionsForAssignmentsAsync(connection, rows.Select(r => r.Id).ToArray(), cancellationToken);
        return rows.Select(r => Map(r, permissions)).ToList();
    }

    public async Task<IReadOnlyList<HandlerPermissionDto>> GetPermissionsByIdsAsync(IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default)
    {
        if (permissionIds.Count == 0)
        {
            return Array.Empty<HandlerPermissionDto>();
        }

        const string sql = """
            SELECT id AS Id, code AS Code, name AS Name
            FROM handler_permissions
            WHERE id = ANY(@Ids);
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var rows = await connection.QueryAsync<HandlerPermissionDto>(new CommandDefinition(sql, new { Ids = permissionIds.ToArray() }, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<HandlerPermissionDto>> GetAllPermissionsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id AS Id, code AS Code, name AS Name
            FROM handler_permissions
            ORDER BY id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var rows = await connection.QueryAsync<HandlerPermissionDto>(new CommandDefinition(sql, cancellationToken: cancellationToken));
        return rows.ToList();
    }

    public async Task<bool> HasActiveAssignmentAsync(long arenaId, Guid handlerUserId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1
                FROM handler_assignments
                WHERE arena_id = @ArenaId
                  AND handler_user_id = @HandlerUserId
                  AND status IN ('Invited', 'Active')
            );
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(sql, new { ArenaId = arenaId, HandlerUserId = handlerUserId }, cancellationToken: cancellationToken));
    }

    public async Task<HandlerAssignmentResponse?> GetActiveAssignmentAsync(long arenaId, Guid handlerUserId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, arena_id AS ArenaId, handler_user_id AS HandlerUserId, status,
                   invited_at AS InvitedAt, accepted_at AS AcceptedAt, revoked_at AS RevokedAt
            FROM handler_assignments
            WHERE arena_id = @ArenaId
              AND handler_user_id = @HandlerUserId
              AND status = 'Active'
            ORDER BY id DESC
            LIMIT 1;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var row = await connection.QuerySingleOrDefaultAsync<AssignmentRow>(new CommandDefinition(sql, new { ArenaId = arenaId, HandlerUserId = handlerUserId }, cancellationToken: cancellationToken));
        if (row is null)
        {
            return null;
        }

        var permissions = await GetPermissionsForAssignmentsAsync(connection, new[] { row.Id }, cancellationToken);
        return Map(row, permissions);
    }

    public async Task<long> CreateAssignmentAsync(long arenaId, Guid handlerUserId, Guid invitedBy, IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default)
    {
        const string insertAssignmentSql = """
            INSERT INTO handler_assignments (arena_id, handler_user_id, status, invited_by, invited_at)
            VALUES (@ArenaId, @HandlerUserId, 'Invited', @InvitedBy, NOW())
            RETURNING id;
            """;

        const string insertPermissionSql = """
            INSERT INTO handler_assignment_permissions (handler_assignment_id, permission_id, granted_by, granted_at)
            VALUES (@AssignmentId, @PermissionId, @GrantedBy, NOW())
            ON CONFLICT (handler_assignment_id, permission_id) DO NOTHING;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var assignmentId = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
                insertAssignmentSql,
                new { ArenaId = arenaId, HandlerUserId = handlerUserId, InvitedBy = invitedBy },
                transaction,
                cancellationToken: cancellationToken));

            foreach (var permissionId in permissionIds.Distinct())
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    insertPermissionSql,
                    new { AssignmentId = assignmentId, PermissionId = permissionId, GrantedBy = invitedBy },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            await transaction.CommitAsync(cancellationToken);
            return assignmentId;
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "23505")
        {
            await transaction.RollbackAsync(cancellationToken);
            throw new InvalidOperationException("Handler is already assigned to this arena.", ex);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task ReplacePermissionsAsync(long assignmentId, Guid grantedBy, IReadOnlyCollection<int> permissionIds, CancellationToken cancellationToken = default)
    {
        const string deleteSql = """
            DELETE FROM handler_assignment_permissions
            WHERE handler_assignment_id = @AssignmentId;
            """;

        const string insertPermissionSql = """
            INSERT INTO handler_assignment_permissions (handler_assignment_id, permission_id, granted_by, granted_at)
            VALUES (@AssignmentId, @PermissionId, @GrantedBy, NOW())
            ON CONFLICT (handler_assignment_id, permission_id) DO NOTHING;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await connection.ExecuteAsync(new CommandDefinition(deleteSql, new { AssignmentId = assignmentId }, transaction, cancellationToken: cancellationToken));

            foreach (var permissionId in permissionIds.Distinct())
            {
                await connection.ExecuteAsync(new CommandDefinition(
                    insertPermissionSql,
                    new { AssignmentId = assignmentId, PermissionId = permissionId, GrantedBy = grantedBy },
                    transaction,
                    cancellationToken: cancellationToken));
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task UpdateStatusAsync(long assignmentId, string status, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE handler_assignments
            SET status = @Status,
                accepted_at = CASE WHEN @Status = 'Active' AND accepted_at IS NULL THEN NOW() ELSE accepted_at END,
                revoked_at = CASE WHEN @Status = 'Revoked' THEN NOW() ELSE revoked_at END
            WHERE id = @AssignmentId;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await connection.ExecuteAsync(new CommandDefinition(sql, new { AssignmentId = assignmentId, Status = status }, cancellationToken: cancellationToken));
    }

    private static async Task<Dictionary<long, List<HandlerPermissionDto>>> GetPermissionsForAssignmentsAsync(
        Npgsql.NpgsqlConnection connection,
        IReadOnlyCollection<long> assignmentIds,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT hap.handler_assignment_id AS AssignmentId,
                   hp.id AS Id,
                   hp.code AS Code,
                   hp.name AS Name
            FROM handler_assignment_permissions hap
            INNER JOIN handler_permissions hp ON hp.id = hap.permission_id
            WHERE hap.handler_assignment_id = ANY(@AssignmentIds)
            ORDER BY hp.id;
            """;

        var rows = await connection.QueryAsync<PermissionRow>(new CommandDefinition(sql, new { AssignmentIds = assignmentIds.ToArray() }, cancellationToken: cancellationToken));
        return rows
            .GroupBy(r => r.AssignmentId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(r => new HandlerPermissionDto(r.Id, r.Code, r.Name)).ToList());
    }

    private static HandlerAssignmentResponse Map(AssignmentRow row, Dictionary<long, List<HandlerPermissionDto>> permissions)
    {
        return new HandlerAssignmentResponse(
            row.Id,
            row.ArenaId,
            row.HandlerUserId,
            row.Status,
            row.InvitedAt,
            row.AcceptedAt,
            row.RevokedAt,
            permissions.TryGetValue(row.Id, out var perms) ? perms : new List<HandlerPermissionDto>());
    }

    private sealed record AssignmentRow(
        long Id,
        long ArenaId,
        Guid HandlerUserId,
        string Status,
        DateTimeOffset InvitedAt,
        DateTimeOffset? AcceptedAt,
        DateTimeOffset? RevokedAt);

    private sealed record PermissionRow(
        long AssignmentId,
        int Id,
        string Code,
        string Name);
}
