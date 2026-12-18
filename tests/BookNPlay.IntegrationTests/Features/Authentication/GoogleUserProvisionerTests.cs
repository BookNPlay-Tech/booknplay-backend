using System.Security.Cryptography;
using System.Text;
using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Domain.Constants.Identity;
using BookNPlay.Domain.Enums.Identity;
using BookNPlay.Infrastructure.Database;
using BookNPlay.Infrastructure.Features.Authentication.Google;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class GoogleUserProvisionerTests
{
    private readonly NpgsqlConnectionFactory _connectionFactory;
    private readonly GoogleUserProvisioner _provisioner;

    public GoogleUserProvisionerTests(IntegrationTestFixture fixture)
    {
        _connectionFactory = new NpgsqlConnectionFactory(fixture.ConnectionString);
        _provisioner = new GoogleUserProvisioner(
            _connectionFactory,
            NullLogger<GoogleUserProvisioner>.Instance);
    }

    [Fact]
    public async Task FindOrCreateUserAsync_NewUser_CreatesUserProfileAndAuthProvider()
    {
        var subject = $"subject-{Guid.NewGuid():N}";
        var email = $"player-{Guid.NewGuid():N}@example.com";
        var googleUser = new GoogleUserInfo(
            subject,
            email,
            EmailVerified: true,
            Name: "Test Player",
            PictureUrl: null);

        var result = await _provisioner.FindOrCreateUserAsync(googleUser);

        Assert.True(result.IsNewUser);
        Assert.False(result.LinkRequired);
        Assert.Null(result.LinkChallengeId);
        Assert.Equal(AccountStatus.Active, result.AccountStatus);
        Assert.Equal("PLAYER", result.RoleCode);
        Assert.Equal("Test Player", result.FullName);
        Assert.Equal(email, result.Email);

        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId AND provider = @provider AND provider_user_id = @subject",
            ("userId", result.UserId),
            ("provider", LoginProviders.Google),
            ("subject", subject)));
        Assert.Equal(0, await CountScalarAsync(
            "SELECT COUNT(*) FROM external_logins WHERE user_id = @userId",
            ("userId", result.UserId)));
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM user_profiles WHERE user_id = @userId",
            ("userId", result.UserId)));
    }

    [Fact]
    public async Task FindOrCreateUserAsync_ExistingExternalLogin_ReturnsSameUser()
    {
        var subject = $"subject-{Guid.NewGuid():N}";
        var email = $"player-{Guid.NewGuid():N}@example.com";
        var googleUser = new GoogleUserInfo(
            subject,
            email,
            EmailVerified: true,
            Name: "Returning Player",
            PictureUrl: null);

        var first = await _provisioner.FindOrCreateUserAsync(googleUser);
        var second = await _provisioner.FindOrCreateUserAsync(googleUser);

        Assert.True(first.IsNewUser);
        Assert.False(second.IsNewUser);
        Assert.False(second.LinkRequired);
        Assert.Equal(first.UserId, second.UserId);
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId AND provider = @provider",
            ("userId", first.UserId),
            ("provider", LoginProviders.Google)));
    }

    [Fact]
    public async Task FindOrCreateUserAsync_ExistingEmail_RequiresLinkAndStoresHashedChallenge()
    {
        var email = $"player-{Guid.NewGuid():N}@example.com";
        var firstSubject = $"subject-{Guid.NewGuid():N}";
        var secondSubject = $"subject-{Guid.NewGuid():N}";
        var firstUser = new GoogleUserInfo(
            firstSubject,
            email,
            EmailVerified: true,
            Name: "Existing Player",
            PictureUrl: null);
        var secondUser = new GoogleUserInfo(
            secondSubject,
            email,
            EmailVerified: true,
            Name: "Existing Player",
            PictureUrl: null);

        var first = await _provisioner.FindOrCreateUserAsync(firstUser);
        var second = await _provisioner.FindOrCreateUserAsync(secondUser);

        Assert.True(first.IsNewUser);
        Assert.False(second.IsNewUser);
        Assert.True(second.LinkRequired);
        Assert.NotNull(second.LinkChallengeId);
        Assert.Equal(64, second.LinkChallengeId!.Length);
        Assert.Equal(first.UserId, second.UserId);
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM users WHERE normalized_email = @email",
            ("email", email.ToLowerInvariant())));
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId AND provider = @provider",
            ("userId", first.UserId),
            ("provider", LoginProviders.Google)));
        Assert.Equal(0, await CountScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE provider = @provider AND provider_user_id = @subject",
            ("provider", LoginProviders.Google),
            ("subject", secondSubject)));
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM account_link_challenges WHERE user_id = @userId AND provider = @provider AND provider_user_id = @subject",
            ("userId", first.UserId),
            ("provider", LoginProviders.Google),
            ("subject", secondSubject)));
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM account_link_challenges WHERE challenge_hash = @hash",
            ("hash", HashChallenge(second.LinkChallengeId))));
        Assert.Equal(0, await CountScalarAsync(
            "SELECT COUNT(*) FROM account_link_challenges WHERE challenge_hash = @plain",
            ("plain", second.LinkChallengeId)));
    }

    [Fact]
    public async Task FindOrCreateUserAsync_MissingSubject_ThrowsArgumentException()
    {
        var googleUser = new GoogleUserInfo(
            " ",
            "player@example.com",
            EmailVerified: true,
            Name: "Invalid Player",
            PictureUrl: null);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _provisioner.FindOrCreateUserAsync(googleUser));
    }

    private static string HashChallenge(string challenge)
    {
        return Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(challenge)));
    }

    private async Task<long> CountScalarAsync(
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
