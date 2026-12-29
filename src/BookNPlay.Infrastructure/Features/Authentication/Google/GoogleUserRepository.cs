using BookNPlay.Domain.Enums.Identity;
using BookNPlay.Infrastructure.Features.Authentication.Google.Models;
using Dapper;
using Npgsql;

namespace BookNPlay.Infrastructure.Features.Authentication.Google;

internal static class GoogleUserRepository
{
    public static async Task<GoogleUserRecord?> FindByExternalLoginAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string provider,
        string subject,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.id AS UserId,
                   u.full_name AS FullName,
                   u.email AS Email,
                   r.code AS RoleCode,
                   u.account_status AS AccountStatus,
                   u.deleted_at IS NOT NULL AS IsDeleted
            FROM user_auth_providers uap
            INNER JOIN users u ON u.id = uap.user_id
            INNER JOIN roles r ON r.id = u.role_id
            WHERE uap.provider = @Provider
              AND uap.provider_user_id = @ProviderSubject
            LIMIT 1;
            """;

        var command = new CommandDefinition(
            sql,
            new { Provider = provider, ProviderSubject = subject },
            transaction,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<GoogleUserRecord>(
            command);
    }

    public static async Task<GoogleUserRecord?> FindByUserIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid userId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.id AS UserId,
                   u.full_name AS FullName,
                   u.email AS Email,
                   r.code AS RoleCode,
                   u.account_status AS AccountStatus,
                   u.deleted_at IS NOT NULL AS IsDeleted
            FROM users u
            INNER JOIN roles r ON r.id = u.role_id
            WHERE u.id = @UserId
            LIMIT 1;
            """;

        var command = new CommandDefinition(
            sql,
            new { UserId = userId },
            transaction,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<GoogleUserRecord>(command);
    }

    public static async Task<GoogleUserRecord?> FindByNormalizedEmailAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string normalizedEmail,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.id AS UserId,
                   u.full_name AS FullName,
                   u.email AS Email,
                   r.code AS RoleCode,
                   u.account_status AS AccountStatus,
                   u.deleted_at IS NOT NULL AS IsDeleted
            FROM users u
            INNER JOIN roles r ON r.id = u.role_id
            WHERE u.normalized_email = @NormalizedEmail
            LIMIT 1;
            """;

        var command = new CommandDefinition(
            sql,
            new { NormalizedEmail = normalizedEmail },
            transaction,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<GoogleUserRecord>(
            command);
    }

    public static async Task<int> GetRoleIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string roleCode,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id
            FROM roles
            WHERE code = @Code
            LIMIT 1;
            """;

        var command = new CommandDefinition(
            sql,
            new { Code = roleCode },
            transaction,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<int>(command);
    }

    public static async Task<Guid> CreateUserAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        int roleId,
        string fullName,
        string? email,
        string? normalizedEmail,
        string? profileImagePath,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO users (
                role_id,
                full_name,
                email,
                normalized_email,
                profile_image_path,
                country_code,
                account_status,
                last_login_at)
            VALUES (
                @RoleId,
                @FullName,
                @Email,
                @NormalizedEmail,
                @ProfileImagePath,
                @CountryCode,
                @AccountStatus,
                NOW())
            RETURNING id;
            """;

        var command = new CommandDefinition(
            sql,
            new
            {
                RoleId = roleId,
                FullName = fullName,
                Email = email,
                NormalizedEmail = normalizedEmail,
                ProfileImagePath = profileImagePath,
                CountryCode = "IN",
                AccountStatus = AccountStatus.Active.ToString()
            },
            transaction,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleAsync<Guid>(command);
    }

    public static async Task CreateProfileAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid userId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO user_profiles (user_id, created_at)
            VALUES (@UserId, NOW())
            ON CONFLICT (user_id) DO NOTHING;
            """;

        var command = new CommandDefinition(
            sql,
            new { UserId = userId },
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public static async Task CreateAuthProviderAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid userId,
        string provider,
        string? providerUserId,
        string? passwordHash,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO user_auth_providers (
                user_id,
                provider,
                provider_user_id,
                password_hash,
                created_at)
            VALUES (
                @UserId,
                @Provider,
                @ProviderUserId,
                @PasswordHash,
                NOW());
            """;

        var command = new CommandDefinition(
            sql,
            new
            {
                UserId = userId,
                Provider = provider,
                ProviderUserId = providerUserId,
                PasswordHash = passwordHash
            },
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public static async Task CreateLinkChallengeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid userId,
        string provider,
        string providerUserId,
        string? providerEmail,
        string challengeHash,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO account_link_challenges (
                user_id,
                provider,
                provider_user_id,
                provider_email,
                challenge_hash,
                expires_at,
                created_at)
            VALUES (
                @UserId,
                @Provider,
                @ProviderUserId,
                @ProviderEmail,
                @ChallengeHash,
                NOW() + make_interval(mins => @ExpiryMinutes),
                NOW());
            """;

        var command = new CommandDefinition(
            sql,
            new
            {
                UserId = userId,
                Provider = provider,
                ProviderUserId = providerUserId,
                ProviderEmail = providerEmail,
                ChallengeHash = challengeHash,
                ExpiryMinutes = GoogleLinkChallenges.ExpiryMinutes
            },
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public static async Task<GoogleLinkChallengeRecord?> FindLinkChallengeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string challengeHash,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT id AS Id,
                   user_id AS UserId,
                   provider AS Provider,
                   provider_user_id AS ProviderUserId,
                   provider_email AS ProviderEmail,
                   expires_at <= NOW() AS IsExpired,
                   consumed_at IS NOT NULL AS IsConsumed
            FROM account_link_challenges
            WHERE challenge_hash = @ChallengeHash
            FOR UPDATE;
            """;

        var command = new CommandDefinition(
            sql,
            new { ChallengeHash = challengeHash },
            transaction,
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<GoogleLinkChallengeRecord>(command);
    }

    public static async Task<bool> ConsumeLinkChallengeAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid challengeId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE account_link_challenges
            SET consumed_at = NOW()
            WHERE id = @ChallengeId
              AND consumed_at IS NULL
              AND expires_at > NOW();
            """;

        var command = new CommandDefinition(
            sql,
            new { ChallengeId = challengeId },
            transaction,
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) == 1;
    }

    public static async Task TouchUserAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid userId,
        string? profileImagePath,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE users
            SET last_login_at = NOW(),
                updated_at = NOW(),
                profile_image_path = COALESCE(profile_image_path, @ProfileImagePath)
            WHERE id = @UserId;
            """;

        var command = new CommandDefinition(
            sql,
            new
            {
                UserId = userId,
                ProfileImagePath = profileImagePath
            },
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }
}
