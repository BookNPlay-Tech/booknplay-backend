using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BookNPlay.Application.Features.Authentication.Jwt.Models;
using BookNPlay.IntegrationTests.Fixtures;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class CurrentUserEndpointTests : IDisposable
{
    private readonly TestApiFactory _factory;

    public CurrentUserEndpointTests(IntegrationTestFixture fixture)
    {
        _factory = fixture.CreateFactory();
    }

    [Fact]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithInvalidToken_ReturnsUnauthorized()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "not-a-valid-token");

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_WithValidToken_ReturnsClaims()
    {
        var client = _factory.CreateClient();
        var userId = Guid.NewGuid();

        var tokenResponse = await client.PostAsJsonAsync(
            "/api/auth/dev-token",
            new
            {
                userId,
                roleCode = "PLAYER",
                email = "player@example.com"
            });
        tokenResponse.EnsureSuccessStatusCode();
        var accessToken = await tokenResponse.Content.ReadFromJsonAsync<AccessToken>();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken!.Token);

        var response = await client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal(userId.ToString(), root.GetProperty("userId").GetString());
        Assert.Equal("PLAYER", root.GetProperty("role").GetString());
        Assert.Equal("player@example.com", root.GetProperty("email").GetString());
    }

    public void Dispose()
    {
        _factory.Dispose();
    }
}
