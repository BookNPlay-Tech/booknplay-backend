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
            FROM external_logins el
            INNER JOIN users u ON u.id = el.user_id
            INNER JOIN roles r ON r.id = u.role_id
            WHERE el.provider = @Provider
              AND el.provider_subject = @ProviderSubject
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

    public static async Task LinkExternalLoginAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid userId,
        string provider,
        string subject,
        string? providerEmail,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO external_logins (
                user_id,
                provider,
                provider_subject,
                provider_email,
                created_at)
            VALUES (
                @UserId,
                @Provider,
                @ProviderSubject,
                @ProviderEmail,
                NOW());
            """;

        var command = new CommandDefinition(
            sql,
            new
            {
                UserId = userId,
                Provider = provider,
                ProviderSubject = subject,
                ProviderEmail = providerEmail
            },
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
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
