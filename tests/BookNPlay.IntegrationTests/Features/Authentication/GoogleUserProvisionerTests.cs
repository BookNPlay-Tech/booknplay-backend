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
    public async Task FindOrCreateUserAsync_NewUser_CreatesUserProfileAndExternalLogin()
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
        Assert.Equal(AccountStatus.Active, result.AccountStatus);
        Assert.Equal("PLAYER", result.RoleCode);
        Assert.Equal("Test Player", result.FullName);
        Assert.Equal(email, result.Email);

        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM external_logins WHERE user_id = @userId AND provider = @provider AND provider_subject = @subject",
            ("userId", result.UserId),
            ("provider", LoginProviders.Google),
            ("subject", subject)));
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
        Assert.Equal(first.UserId, second.UserId);
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM external_logins WHERE user_id = @userId AND provider = @provider",
            ("userId", first.UserId),
            ("provider", LoginProviders.Google)));
    }

    [Fact]
    public async Task FindOrCreateUserAsync_ExistingEmail_LinksNewExternalLogin()
    {
        var email = $"player-{Guid.NewGuid():N}@example.com";
        var firstUser = new GoogleUserInfo(
            $"subject-{Guid.NewGuid():N}",
            email,
            EmailVerified: true,
            Name: "Existing Player",
            PictureUrl: null);
        var secondUser = new GoogleUserInfo(
            $"subject-{Guid.NewGuid():N}",
            email,
            EmailVerified: true,
            Name: "Existing Player",
            PictureUrl: null);

        var first = await _provisioner.FindOrCreateUserAsync(firstUser);
        var second = await _provisioner.FindOrCreateUserAsync(secondUser);

        Assert.True(first.IsNewUser);
        Assert.False(second.IsNewUser);
        Assert.Equal(first.UserId, second.UserId);
        Assert.Equal(2, await CountScalarAsync(
            "SELECT COUNT(*) FROM external_logins WHERE user_id = @userId AND provider = @provider",
            ("userId", first.UserId),
            ("provider", LoginProviders.Google)));
        Assert.Equal(1, await CountScalarAsync(
            "SELECT COUNT(*) FROM users WHERE normalized_email = @email",
            ("email", email.ToLowerInvariant())));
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
