using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.Infrastructure.Database;
using Dapper;
using Npgsql;

namespace BookNPlay.Infrastructure.Features.Authentication.Login;

public sealed class Accounts(IDbConnectionFactory factory) : IAccounts
{
    public async Task<bool> Taken(string username, string phone)
    {
        await using var db = await factory.CreateConnectionAsync();
        return await db.ExecuteScalarAsync<bool>("""
            SELECT EXISTS(SELECT 1 FROM users WHERE normalized_user_name=@name OR phone_number=@phone)
            """, new { name = username.ToUpperInvariant(), phone });
    }

    public async Task<Guid?> Register(Registration registration)
    {
        await using var db = await factory.CreateConnectionAsync();
        try
        {
            return await db.QuerySingleAsync<Guid>("""
                WITH player AS (
                    INSERT INTO users(role_id, user_name, normalized_user_name, password_hash, full_name,
                        city, phone_number, phone_verified_at, country_code, last_login_at)
                    VALUES ((SELECT id FROM roles WHERE code='PLAYER'), @Username, upper(@Username),
                        @PasswordHash, @FullName, @City, @PhoneNumber, now(), 'IN', now()) RETURNING id
                ), provider AS (
                    INSERT INTO user_auth_providers(user_id, provider, provider_user_id, password_hash, created_at)
                    SELECT id, 'Local', NULL, @PasswordHash, now() FROM player
                )
                INSERT INTO user_profiles(user_id, preferred_city) SELECT id, @City FROM player RETURNING user_id
                """, registration);
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation) { return null; }
    }

    public async Task<PasswordAccount?> Find(string username)
    {
        await using var db = await factory.CreateConnectionAsync();
        return await db.QuerySingleOrDefaultAsync<PasswordAccount>("""
            SELECT u.id AS UserId, u.phone_number AS PhoneNumber, uap.password_hash AS PasswordHash
            FROM users u
            JOIN user_auth_providers uap ON uap.user_id = u.id AND uap.provider = 'Local'
            WHERE u.normalized_user_name=@name AND uap.password_hash IS NOT NULL
              AND u.phone_verified_at IS NOT NULL
              AND u.phone_number IS NOT NULL AND u.account_status='Active' AND u.deleted_at IS NULL
            """, new { name = username.ToUpperInvariant() });
    }

    public async Task<Profile?> Read(Guid userId)
    {
        await using var db = await factory.CreateConnectionAsync();
        return await db.QuerySingleOrDefaultAsync<Profile>("""
            SELECT u.id AS UserId, u.full_name AS FullName, u.email, r.code AS RoleCode, u.city
            FROM users u JOIN roles r ON r.id=u.role_id
            WHERE u.id=@userId AND u.account_status='Active' AND u.deleted_at IS NULL
            """, new { userId });
    }

    public async Task Update(Guid userId, string fullName, string city)
    {
        await using var db = await factory.CreateConnectionAsync();
        await db.ExecuteAsync("""
            WITH updated AS (
                UPDATE users SET full_name=@fullName, city=@city, updated_at=now()
                WHERE id=@userId AND deleted_at IS NULL AND account_status='Active' RETURNING id
            )
            INSERT INTO user_profiles(user_id, preferred_city) SELECT id, @city FROM updated
            ON CONFLICT(user_id) DO UPDATE SET preferred_city=@city, updated_at=now()
            """, new { userId, fullName, city });
    }
}
