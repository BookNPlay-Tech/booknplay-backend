using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Application.Features.Authentication.Jwt.Settings;
using BookNPlay.Domain.Constants.Identity;
using BookNPlay.Infrastructure.Database;
using BookNPlay.Infrastructure.Features.Authentication.Google;
using BookNPlay.Infrastructure.Features.Authentication.Jwt;
using BookNPlay.IntegrationTests.Fakes;
using BookNPlay.IntegrationTests.Fixtures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class GoogleLinkEndpointTests : IDisposable
{
    private const string TestJwtKey = "0123456789abcdef0123456789abcdef0123456789abcdef";
    private readonly FakeGoogleTokenValidator _validator = new();
    private readonly NpgsqlConnectionFactory _connectionFactory;
    private readonly GoogleUserProvisioner _provisioner;
    private readonly TestApiFactory _factory;

    public GoogleLinkEndpointTests(IntegrationTestFixture fixture)
    {
        _connectionFactory = new NpgsqlConnectionFactory(fixture.ConnectionString);
        _provisioner = new GoogleUserProvisioner(
            _connectionFactory,
            NullLogger<GoogleUserProvisioner>.Instance);
        _factory = fixture.CreateFactory(services =>
        {
            services.RemoveAll<IGoogleTokenValidator>();
            services.AddSingleton<IGoogleTokenValidator>(_validator);
        });
    }

    [Fact]
    public async Task LinkGoogle_WithoutAuthentication_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/link/google",
            new GoogleLinkRequest
            {
                IdToken = "valid-token",
                ChallengeId = new string('A', 64)
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LinkGoogle_ValidLocalSessionAndChallenge_LinksAndReturnsProfile()
    {
        var email = UniqueEmail();
        var userId = await SeedUserAsync(email);
        var googleUser = new GoogleUserInfo(
            $"subject-{Guid.NewGuid():N}",
            email,
            EmailVerified: true,
            Name: "Existing Player",
            PictureUrl: null);
        var challenge = await CreateChallengeAsync(googleUser);
        _validator.User = googleUser;
        var client = _factory.CreateClient();
        var token = await CreateAccessTokenAsync(client, userId);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync(
            "/api/auth/link/google",
            new GoogleLinkRequest
            {
                IdToken = "valid-token",
                ChallengeId = challenge
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(userId, body.RootElement.GetProperty("userId").GetGuid());
        Assert.Equal(email, body.RootElement.GetProperty("email").GetString());
        Assert.Equal(1, await ScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId AND provider = @provider AND provider_user_id = @subject",
            ("userId", userId),
            ("provider", LoginProviders.Google),
            ("subject", googleUser.Subject)));
        Assert.Equal(1, await ScalarAsync(
            "SELECT COUNT(*) FROM account_link_challenges WHERE user_id = @userId AND consumed_at IS NOT NULL",
            ("userId", userId)));
    }

    [Fact]
    public async Task LinkGoogle_StaleAuthenticationTime_ReturnsReauthRequired()
    {
        var email = UniqueEmail();
        var userId = await SeedUserAsync(email);
        var googleUser = new GoogleUserInfo(
            $"subject-{Guid.NewGuid():N}",
            email,
            EmailVerified: true,
            Name: "Existing Player",
            PictureUrl: null);
        var challenge = await CreateChallengeAsync(googleUser);
        _validator.User = googleUser;
        var client = _factory.CreateClient();
        var token = CreateStaleAccessToken(userId);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync(
            "/api/auth/link/google",
            new GoogleLinkRequest
            {
                IdToken = "valid-token",
                ChallengeId = challenge
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("reauth_required", body.RootElement.GetProperty("code").GetString());
        Assert.Equal(0, await ScalarAsync(
            "SELECT COUNT(*) FROM user_auth_providers WHERE user_id = @userId",
            ("userId", userId)));
    }

    public void Dispose()
    {
        _factory.Dispose();
    }

    private async Task<string> CreateChallengeAsync(GoogleUserInfo googleUser)
    {
        var provisioned = await _provisioner.FindOrCreateUserAsync(googleUser);
        Assert.True(provisioned.LinkRequired);
        Assert.NotNull(provisioned.LinkChallengeId);
        return provisioned.LinkChallengeId!;
    }

    private static async Task<string> CreateAccessTokenAsync(
        HttpClient client,
        Guid userId)
    {
        var tokenResponse = await client.PostAsJsonAsync(
            "/api/auth/dev-token",
            new
            {
                userId,
                roleCode = "PLAYER",
                email = (string?)null
            });
        tokenResponse.EnsureSuccessStatusCode();
        using var body = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("token").GetString()!;
    }

    private static string CreateStaleAccessToken(Guid userId)
    {
        var settings = new JwtSettings
        {
            Issuer = "BookNPlay",
            Audience = "BookNPlay.Client",
            Key = TestJwtKey,
            AccessTokenMinutes = 60
        };
        var service = new JwtTokenService(Options.Create(settings));
        return service.CreateAccessToken(
            userId,
            "PLAYER",
            authenticatedAt: DateTimeOffset.UtcNow.AddMinutes(-30)).Token;
    }

    private static string UniqueEmail()
    {
        return $"link-endpoint-{Guid.NewGuid():N}@example.com";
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
