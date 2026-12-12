using BookNPlay.Infrastructure.Database;
using BookNplay.Infrastructure.Database.Migrations;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                       ?? throw new InvalidOperationException("PostgreSQL connection string is not configured.");

builder.Services.AddScoped<IDbConnectionFactory>(_ => new NpgsqlConnectionFactory(connectionString));

builder.Services.AddScoped<DatabaseMigrationRunner>();

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

if (args.Contains("--preview-migrations"))
{
    using var scope = app.Services.CreateScope();
    var runner = scope.ServiceProvider.GetRequiredService<DatabaseMigrationRunner>();
    runner.PreviewMigrations();
    return;
}

if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    var runner = scope.ServiceProvider.GetRequiredService<DatabaseMigrationRunner>();
    runner.RunMigrations();
    return;
}

app.MapGet("/api/database/health", async (IDbConnectionFactory connectionFactory) =>
{
    await using var connection = await connectionFactory.CreateConnectionAsync();
    await using var command = new Npgsql.NpgsqlCommand( "SELECT current_database(), version();", connection);
    await using var reader = await command.ExecuteReaderAsync();
    await reader.ReadAsync();
    return Results.Ok(new
    {
        Database = reader.GetString(0),
        Version = reader.GetString(1)
    });
});

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();