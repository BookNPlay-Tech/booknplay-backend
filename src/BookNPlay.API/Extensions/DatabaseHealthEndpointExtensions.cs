using BookNPlay.Infrastructure.Database;
using Npgsql;

namespace BookNPlay.API.Extensions;

public static class DatabaseHealthEndpointExtensions
{
    public static IEndpointRouteBuilder MapDatabaseHealth(this WebApplication app)
    {
        app.MapGet("/api/database/health", async (
            IDbConnectionFactory connectionFactory) =>
        {
            try
            {
                await using var connection =
                    await connectionFactory.CreateConnectionAsync();

                await using var command = new NpgsqlCommand(
                    "SELECT current_database(), version();",
                    connection);

                await using var reader = await command.ExecuteReaderAsync();
                await reader.ReadAsync();

                return Results.Ok(new
                {
                    Database = reader.GetString(0),
                    Version = reader.GetString(1)
                });
            }
            catch (Exception exception)
            {
                app.Logger.LogError(exception, "Database health check failed.");

                return Results.Json(
                    new { message = "Database is unavailable." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        });

        return app;
    }
}
