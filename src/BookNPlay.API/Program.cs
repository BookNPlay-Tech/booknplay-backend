
using BookNplay.Infrastructure.Database.Migrations;
using BookNplay.Infrastructure.Features.Otp.WhatsApp;
using BookNPlay.API.Features.Authentication.Endpoints;
using BookNPlay.API.Middlewares;
using BookNPlay.API.Features.Authentication.Extensions;
using BookNPlay.API.Filters;
using BookNPlay.API.Hubs;
using BookNPlay.Application;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Infrastructure;
using BookNPlay.Infrastructure.Database;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using StackExchange.Redis;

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
builder.Services.Configure<OtpSettings>(builder.Configuration.GetSection("Otp"));

// Redis connection
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var connectionString = builder.Configuration
        .GetSection("Redis")["ConnectionString"]
        ?? throw new InvalidOperationException(
            "Redis connection string is missing.");

    return ConnectionMultiplexer.Connect(connectionString);
});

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

builder.Services.Configure<WhatsAppSettings>(
    builder.Configuration.GetSection("WhatsApp"));

builder.Services.AddHttpClient<IWhatsAppService, WhatsAppService>(
    (serviceProvider, client) =>
    {
        var settings = serviceProvider
            .GetRequiredService<IOptions<WhatsAppSettings>>()
            .Value;

        client.BaseAddress = new Uri(
            settings.BaseUrl.TrimEnd('/') + "/");
    });

var app = builder.Build();

app.UseMiddleware<GlobalExceptionMiddleware>();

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


app.MapGet("/tmp/sports", async (BookNPlay.Application.Features.Sports.Interfaces.ISportRepository r) =>
    Results.Ok(await r.GetAllAsync(false)));
app.MapGet("/tmp/formats", async (BookNPlay.Application.Features.SportFormats.Interfaces.ISportFormatRepository r) =>
    Results.Ok(await r.GetAllAsync(0, false)));


app.Run();
