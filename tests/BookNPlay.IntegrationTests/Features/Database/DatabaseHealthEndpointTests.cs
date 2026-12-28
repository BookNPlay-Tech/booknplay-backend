using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookNPlay.IntegrationTests.Fakes;
using BookNPlay.IntegrationTests.Fixtures;
using BookNPlay.Infrastructure.Database;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace BookNPlay.IntegrationTests.Features.Database;

[Collection(IntegrationCollection.Name)]
public sealed class DatabaseHealthEndpointTests : IDisposable
{
    private readonly TestApiFactory _healthyFactory;
    private readonly TestApiFactory _unhealthyFactory;

    public DatabaseHealthEndpointTests(IntegrationTestFixture fixture)
    {
        _healthyFactory = fixture.CreateFactory();
        _unhealthyFactory = fixture.CreateFactory(services =>
        {
            services.RemoveAll<IDbConnectionFactory>();
            services.AddScoped<IDbConnectionFactory, ThrowingDbConnectionFactory>();
        });
    }

    [Fact]
    public async Task DatabaseHealth_WhenDatabaseIsAvailable_ReturnsOk()
    {
        var client = _healthyFactory.CreateClient();

        var response = await client.GetAsync("/api/database/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;
        Assert.Equal("neondb", root.GetProperty("database").GetString());
        Assert.Contains("PostgreSQL", root.GetProperty("version").GetString());
    }

    [Fact]
    public async Task DatabaseHealth_WhenDatabaseIsUnavailable_ReturnsServiceUnavailable()
    {
        var client = _unhealthyFactory.CreateClient();

        var response = await client.GetAsync("/api/database/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<MessageResponse>();
        Assert.Equal("Database is unavailable.", body?.Message);
    }

    public void Dispose()
    {
        _healthyFactory.Dispose();
        _unhealthyFactory.Dispose();
    }

    private sealed record MessageResponse(string? Message);
}
