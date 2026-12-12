
using DbUp;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace BookNplay.Infrastructure.Database.Migrations;

public sealed class DatabaseMigrationRunner
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<DatabaseMigrationRunner> _logger;

    public DatabaseMigrationRunner(
        IConfiguration configuration,
        ILogger<DatabaseMigrationRunner> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    private (string ConnectionString, string MigrationPath)
        GetMigrationSettings()
    {
        var connectionString =
            _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Database connection string is missing.");

        var connectionBuilder =
            new NpgsqlConnectionStringBuilder(connectionString);

        if (!string.Equals(
                connectionBuilder.Database,
                "neondb",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Migration aborted: Expected database 'neondb'.");
        }

        var migrationPath = Path.Combine(
            AppContext.BaseDirectory,
            "database",
            "migrations");

        if (!Directory.Exists(migrationPath))
            throw new DirectoryNotFoundException(
                $"Migration directory not found: {migrationPath}");

        return (connectionString, migrationPath);
    }

    public void PreviewMigrations()
    {
        var settings = GetMigrationSettings();

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(settings.ConnectionString)
            .WithScriptsFromFileSystem(settings.MigrationPath)
            .LogToConsole()
            .Build();

        var pendingScripts = upgrader.GetScriptsToExecute();

        _logger.LogInformation(
            "Pending migrations: {Count}",
            pendingScripts.Count);

        foreach (var script in pendingScripts)
        {
            _logger.LogInformation(
                "Pending migration: {Script}",
                script.Name);
        }
    }

    public void RunMigrations()
    {
        var settings = GetMigrationSettings();

        var upgrader = DeployChanges.To
            .PostgresqlDatabase(settings.ConnectionString)
            .WithScriptsFromFileSystem(settings.MigrationPath)
            .LogToConsole()
            .Build();

        var result = upgrader.PerformUpgrade();

        if (!result.Successful)
        {
            _logger.LogError(
                result.Error,
                "Database migration failed.");

            throw result.Error;
        }

        _logger.LogInformation(
            "Database migrations completed successfully.");
    }
}
