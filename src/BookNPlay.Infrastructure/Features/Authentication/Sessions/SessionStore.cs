using BookNPlay.Application.Features.Authentication.Sessions;
using BookNPlay.Infrastructure.Database;
using Dapper;

namespace BookNPlay.Infrastructure.Features.Authentication.Sessions;

public sealed class SessionStore(IDbConnectionFactory factory) : ISessionStore
{
    public async Task<RefreshSession?> Find(string refresh)
    {
        await using var db = await factory.CreateConnectionAsync();
        var row = await db.QuerySingleOrDefaultAsync<RefreshSessionRow>("""
            SELECT s.user_id AS UserId,
                   COALESCE(
                       (SELECT MIN(f.created_at)
                        FROM refresh_tokens f
                        WHERE f.family_id = s.family_id),
                       s.created_at) AS AuthenticatedAt
            FROM refresh_tokens s
            WHERE s.token_hash=@refresh AND s.expires_at>now()
            """, new { refresh });
        return row == null
            ? null
            : new RefreshSession(
                row.UserId,
                new DateTimeOffset(DateTime.SpecifyKind(row.AuthenticatedAt, DateTimeKind.Utc)));
    }

    public async Task<bool> Active(string access, Guid userId, string role)
    {
        await using var db = await factory.CreateConnectionAsync();
        return await db.ExecuteScalarAsync<bool>("""
            SELECT EXISTS(SELECT 1 FROM refresh_tokens s JOIN users u ON u.id=s.user_id JOIN roles r ON r.id=u.role_id
            WHERE s.access_hash=@access AND u.id=@userId AND r.code=@role AND s.revoked_at IS NULL
              AND s.expires_at>now() AND u.account_status='Active' AND u.deleted_at IS NULL)
            """, new { access, userId, role });
    }

    public async Task<bool> Save(Guid userId, string access, string refresh, string? previous)
    {
        await using var db = await factory.CreateConnectionAsync();
        await using var tx = await db.BeginTransactionAsync();
        var family = Guid.NewGuid();
        if (previous != null)
        {
            var old = await db.QuerySingleOrDefaultAsync<(Guid Family, bool Revoked)>("""
                SELECT family_id, revoked_at IS NOT NULL FROM refresh_tokens
                WHERE user_id=@userId AND token_hash=@previous AND expires_at>now() FOR UPDATE
                """, new { userId, previous }, tx);
            if (old.Family == Guid.Empty) return false;
            family = old.Family;
            if (old.Revoked)
            {
                await db.ExecuteAsync("""
                    UPDATE refresh_tokens SET revoked_at=coalesce(revoked_at,now()), reuse_detected_at=now()
                    WHERE family_id=@family
                    """, new { family }, tx);
                await tx.CommitAsync();
                return false;
            }
        }
        var id = await db.QuerySingleAsync<long>("""
            INSERT INTO refresh_tokens(user_id, token_hash, access_hash, family_id, expires_at)
            VALUES (@userId,@refresh,@access,@family,now()+interval '7 days') RETURNING id
            """, new { userId, refresh, access, family }, tx);
        if (previous != null)
            await db.ExecuteAsync("UPDATE refresh_tokens SET revoked_at=now(), replaced_by_token_id=@id WHERE token_hash=@previous",
                new { id, previous }, tx);
        await tx.CommitAsync();
        return true;
    }

    public async Task Revoke(string? refresh, string? access, Guid? allForUser)
    {
        await using var db = await factory.CreateConnectionAsync();
        await db.ExecuteAsync("""
            UPDATE refresh_tokens SET revoked_at=now() WHERE revoked_at IS NULL AND
            (user_id=@allForUser OR token_hash=@refresh OR access_hash=@access)
            """, new { refresh, access, allForUser });
    }

    private sealed class RefreshSessionRow
    {
        public Guid UserId { get; set; }
        public DateTime AuthenticatedAt { get; set; }
    }
}
