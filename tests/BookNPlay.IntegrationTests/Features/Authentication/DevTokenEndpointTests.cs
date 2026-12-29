using System.Net;
using System.Net.Http.Json;
using BookNPlay.Application.Features.Authentication.Jwt.Models;
using BookNPlay.IntegrationTests.Fixtures;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Authentication;

[Collection(IntegrationCollection.Name)]
public sealed class DevTokenEndpointTests : IDisposable
{
    private readonly IntegrationTestFixture _fixture;
    private readonly TestApiFactory _developmentFactory;
    private readonly TestApiFactory _productionFactory;

    public DevTokenEndpointTests(IntegrationTestFixture fixture)
    {
        _fixture = fixture;
        _developmentFactory = fixture.CreateFactory();
        _productionFactory = fixture.CreateFactory(environment: "Production");
    }

    [Fact]
    public async Task DevToken_InDevelopment_ReturnsAccessToken()
    {
        var client = _developmentFactory.CreateClient();
        var userId = Guid.NewGuid();

        var response = await client.PostAsJsonAsync(
            "/api/auth/dev-token",
            new
            {
                userId,
                roleCode = "PLAYER",
                email = "dev@example.com"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var token = await response.Content.ReadFromJsonAsync<AccessToken>();
        Assert.NotNull(token);
        Assert.False(string.IsNullOrWhiteSpace(token!.Token));
        Assert.True(token.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task DevToken_InProduction_IsNotMapped()
    {
        var client = _productionFactory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/dev-token",
            new
            {
                userId = Guid.NewGuid(),
                roleCode = "PLAYER",
                email = "dev@example.com"
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public void Dispose()
    {
        _developmentFactory.Dispose();
        _productionFactory.Dispose();
    }
}
