
using BookNPlay.API.Features.Authentication.Endpoints;
using BookNPlay.API.Features.Authentication.Extensions;
using BookNPlay.API.Filters;
using BookNPlay.Application;
using BookNPlay.Infrastructure;
using BookNPlay.Infrastructure.Database;
using BookNplay.Infrastructure.Database.Migrations;
using Microsoft.OpenApi;
using BookNPlay.API.Hubs;

var builder = WebApplication.CreateBuilder(args);

// PostgreSQL connection
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "PostgreSQL connection string is not configured.");

builder.Services.AddScoped<IDbConnectionFactory>(
    _ => new NpgsqlConnectionFactory(connectionString));

builder.Services.AddScoped<DatabaseMigrationRunner>();

// Register application and infrastructure services
builder.Services.AddControllers(options =>
{
    options.Filters.Add<FluentValidationFilter>();
});
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);

builder.Services.AddSignalR();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "BookNPlay API",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter the JWT access token."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

var app = builder.Build();

// Preview database migrations
if (args.Contains("--preview-migrations"))
{
    using var scope = app.Services.CreateScope();
    var runner = scope.ServiceProvider
        .GetRequiredService<DatabaseMigrationRunner>();

    runner.PreviewMigrations();
    return;
}

// Run database migrations
if (args.Contains("--migrate"))
{
    using var scope = app.Services.CreateScope();
    var runner = scope.ServiceProvider
        .GetRequiredService<DatabaseMigrationRunner>();

    runner.RunMigrations();
    return;
}

// Database health endpoint
app.MapGet("/api/database/health", async (
    IDbConnectionFactory connectionFactory) =>
{
    await using var connection =
        await connectionFactory.CreateConnectionAsync();

    await using var command = new Npgsql.NpgsqlCommand(
        "SELECT current_database(), version();",
        connection);

    await using var reader = await command.ExecuteReaderAsync();
    await reader.ReadAsync();

    return Results.Ok(new
    {
        Database = reader.GetString(0),
        Version = reader.GetString(1)
    });
});

// Configure HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();
app.MapJwtAuthEndpoints(app.Environment);
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();
