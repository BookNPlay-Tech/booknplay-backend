using BookNPlay.Infrastructure.Database.Migrations;
using BookNPlay.Infrastructure.Database;

namespace BookNPlay.API.Extensions;

public static class DatabaseServiceExtensions
{
    public static IServiceCollection AddDatabaseServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "PostgreSQL connection string is not configured.");

        services.AddScoped<IDbConnectionFactory>(
            _ => new NpgsqlConnectionFactory(connectionString));
        services.AddScoped<DatabaseMigrationRunner>();

        return services;
    }
}
