using BookNplay.Infrastructure.Database.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.PostgreSql;
using Testcontainers.Redis;

namespace BookNPlay.IntegrationTests.Fixtures;

public sealed class IntegrationTestFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17")
        .WithDatabase("neondb")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private readonly RedisContainer _redis = new RedisBuilder("redis:7-alpine")
        .Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public string RedisConnectionString => _redis.GetConnectionString();

    public TestApiFactory CreateFactory(
        Action<Microsoft.Extensions.DependencyInjection.IServiceCollection>? configureServices = null,
        string environment = "Development",
        string otpDeliveryProvider = "WhatsApp",
        bool includeWhatsAppCredentials = true,
        string? otpDeliveryMode = null)
    {
        return new TestApiFactory(
            ConnectionString,
            RedisConnectionString,
            environment,
            configureServices,
            otpDeliveryProvider,
            includeWhatsAppCredentials,
            otpDeliveryMode);
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        await _redis.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = ConnectionString
            })
            .Build();

        var runner = new DatabaseMigrationRunner(
            configuration,
            NullLogger<DatabaseMigrationRunner>.Instance);

        runner.RunMigrations();
    }

    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
        await _redis.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<IntegrationTestFixture>
{
    public const string Name = "Integration";
}
