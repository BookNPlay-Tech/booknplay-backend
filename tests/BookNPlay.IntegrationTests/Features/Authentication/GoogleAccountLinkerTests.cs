using System.Security.Cryptography;
using System.Text;
using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Domain.Constants.Identity;
using BookNPlay.Infrastructure.Database;
using BookNPlay.Infrastructure.Features.Authentication.Google;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class GoogleAccountLinkerTests
{
    private readonly NpgsqlConnectionFactory _connectionFactory;
    private readonly GoogleUserProvisioner _provisioner;
    private readonly GoogleAccountLinker _linker;

    public GoogleAccountLinkerTests(IntegrationTestFixture fixture)
    {
        _connectionFactory = new NpgsqlConnectionFactory(fixture.ConnectionString);
        _provisioner = new GoogleUserProvisioner(
            _connectionFactory,
            NullLogger<GoogleUserProvisioner>.Instance);
        _linker = new GoogleAccountLinker(_connectionFactory);
    }

    [Fact]
    public async Task LinkAsync_ValidChallenge_LinksGoogleAccountAndConsumesChallenge()
    {
        var email = UniqueEmail();
        var userId = await SeedUserAsync(email);
        var subject = $"subject-{Guid.NewGuid():N}";
        var googleUser = CreateGoogleUser(subject, email);

        var provisioned = await _provisioner.FindOrCreateUserAsync(googleUser);
        Assert.True(provisioned.LinkRequired);
        Assert.NotNull(provisioned.LinkChallengeId);

        var result = await _linker.LinkAsync(
            userId,
            provisioned.LinkChallengeId!,
            googleUser);

        Assert.Equal(GoogleLinkStatus.Linked, result.Status);
        Assert.Equal(1, await ScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId AND provider = @provider AND provider_user_id = @subject",
            ("userId", userId),
            ("provider", LoginProviders.Google),
            ("subject", subject)));
        Assert.Equal(1, await ScalarAsync(
            "SELECT COUNT(*) FROM account_link_challenges WHERE user_id = @userId AND consumed_at IS NOT NULL",
            ("userId", userId)));

        var replay = await _linker.LinkAsync(
            userId,
            provisioned.LinkChallengeId!,
            googleUser);
        Assert.Equal(GoogleLinkStatus.InvalidChallenge, replay.Status);
    }

    [Fact]
    public async Task LinkAsync_ChallengeForDifferentUser_ReturnsUserMismatch()
    {
        var email = UniqueEmail();
        var userId = await SeedUserAsync(email);
        var otherUserId = await SeedUserAsync(UniqueEmail());
        var googleUser = CreateGoogleUser($"subject-{Guid.NewGuid():N}", email);

        var provisioned = await _provisioner.FindOrCreateUserAsync(googleUser);
        var result = await _linker.LinkAsync(
            otherUserId,
            provisioned.LinkChallengeId!,
            googleUser);

        Assert.Equal(GoogleLinkStatus.UserMismatch, result.Status);
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId",
            ("userId", userId)));
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM account_link_challenges WHERE user_id = @userId AND consumed_at IS NOT NULL",
            ("userId", userId)));
    }

    [Fact]
    public async Task LinkAsync_GoogleSubjectLinkedToAnotherUser_ReturnsIdentityAlreadyLinked()
    {
        var googleUser = CreateGoogleUser($"subject-{Guid.NewGuid():N}", UniqueEmail());
        await _provisioner.FindOrCreateUserAsync(googleUser);
        var targetUserId = await SeedUserAsync(UniqueEmail());
        var challenge = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        await using (var connection = await _connectionFactory.CreateConnectionAsync())
        {
            var command = new NpgsqlCommand("""
                INSERT INTO account_link_challenges (
                    user_id,
                    provider,
                    provider_user_id,
                    provider_email,
                    challenge_hash,
                    expires_at,
                    created_at)
                VALUES (
                    @userId,
                    @provider,
                    @providerUserId,
                    @providerEmail,
                    @challengeHash,
                    NOW() + INTERVAL '10 minutes',
                    NOW());
                """, connection);
            command.Parameters.AddWithValue("userId", targetUserId);
            command.Parameters.AddWithValue("provider", LoginProviders.Google);
            command.Parameters.AddWithValue("providerUserId", googleUser.Subject);
            command.Parameters.AddWithValue("providerEmail", googleUser.Email!);
            command.Parameters.AddWithValue("challengeHash", HashChallenge(challenge));
            await command.ExecuteNonQueryAsync();
        }

        var result = await _linker.LinkAsync(targetUserId, challenge, googleUser);

        Assert.Equal(GoogleLinkStatus.IdentityAlreadyLinked, result.Status);
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId",
            ("userId", targetUserId)));
    }

    [Fact]
    public async Task LinkAsync_UnverifiedGoogleEmail_ReturnsUnverifiedEmail()
    {
        var userId = await SeedUserAsync(UniqueEmail());
        var googleUser = new GoogleUserInfo(
            $"subject-{Guid.NewGuid():N}",
            UniqueEmail(),
            EmailVerified: false,
            Name: "Unverified",
            PictureUrl: null);

        var result = await _linker.LinkAsync(
            userId,
            new string('A', 64),
            googleUser);

        Assert.Equal(GoogleLinkStatus.UnverifiedEmail, result.Status);
    }

    private static GoogleUserInfo CreateGoogleUser(string subject, string email)
    {
        return new GoogleUserInfo(
            subject,
            email,
            EmailVerified: true,
            Name: "Existing Player",
            PictureUrl: null);
    }

    private static string UniqueEmail()
    {
        return $"link-{Guid.NewGuid():N}@example.com";
    }

    private static string HashChallenge(string challenge)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(challenge)));
    }

    private async Task<Guid> SeedUserAsync(string email)
    {
        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var command = new NpgsqlCommand("""
            INSERT INTO users (
                role_id,
                full_name,
                email,
                normalized_email,
                account_status,
                country_code)
            VALUES (
                (SELECT id FROM roles WHERE code = 'PLAYER'),
                'Existing Player',
                @email,
                @normalizedEmail,
                'Active',
                'IN')
            RETURNING id;
            """, connection);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue("normalizedEmail", email.ToLowerInvariant());
        return (Guid)(await command.ExecuteScalarAsync())!;
    }

    private async Task<long> ScalarAsync(
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return Convert.ToInt64(await command.ExecuteScalarAsync());
    }
}
