using BookNplay.Infrastructure.Database.Migrations;

namespace BookNPlay.API.Extensions;

public static class DatabaseMigrationExtensions
{
    public static bool RunMigrationCommand(this WebApplication app, string[] args)
    {
        if (!args.Contains("--preview-migrations") && !args.Contains("--migrate"))
        {
            return false;
        }

        using var scope = app.Services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<DatabaseMigrationRunner>();

        if (args.Contains("--preview-migrations"))
        {
            runner.PreviewMigrations();
        }
        else
        {
            runner.RunMigrations();
        }

        return true;
    }
}
