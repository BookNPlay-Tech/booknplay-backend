
using System.Threading.RateLimiting;
using BookNPlay.API.Features.Authentication.Cookies;
using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.Application.Features.Authentication.Sessions;
using BookNPlay.Infrastructure.Features.Authentication.Login;
using BookNPlay.Infrastructure.Features.Authentication.Sessions;
using Microsoft.AspNetCore.Identity;
using BookNplay.Infrastructure.Database.Migrations;
using BookNplay.Infrastructure.Features.Otp.Redis;
using BookNplay.Infrastructure.Features.Otp.WhatsApp;
using BookNPlay.API.Features.Authentication.Endpoints;
using BookNPlay.API.Features.Authentication.Extensions;
using BookNPlay.API.Filters;
using BookNPlay.API.Hubs;
using BookNPlay.Application;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Application.Features.Otp.Services;
using BookNPlay.Infrastructure;
using BookNPlay.Infrastructure.Database;
using Microsoft.AspNetCore.RateLimiting;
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
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAccounts, Accounts>();
builder.Services.AddScoped<ILoginChallenges, RedisLoginChallenges>();
builder.Services.AddScoped<ISessionStore, SessionStore>();
builder.Services.AddScoped<IBrowserSession, BrowserSession>();
builder.Services.AddScoped<IPasswordHasher<string>, PasswordHasher<string>>();
builder.Services.Configure<PasswordHasherOptions>(o => o.IterationCount = 210000);

builder.Services.AddSignalR();

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddOptions<OtpSettings>()
    .Bind(builder.Configuration.GetSection("Otp"))
    .Validate(
        settings => settings.Length is >= 4 and <= 9,
        "OTP length must be between 4 and 9.")
    .Validate(
        settings => settings.ExpiryInMinutes > 0,
        "OTP expiry must be positive.")
    .Validate(
        settings => settings.ResendCooldownInSeconds >= 0,
        "OTP resend cooldown cannot be negative.")
    .Validate(
        settings => settings.MaxVerificationAttempts > 0,
        "OTP max verification attempts must be positive.")
    .Validate(
        settings => settings.HashingKey.Length >= 32,
        "OTP hashing key must be at least 32 characters.")
    .ValidateOnStart();

// Redis connection
var redisConnectionString = builder.Configuration
    .GetSection("Redis")["ConnectionString"];

if (string.IsNullOrWhiteSpace(redisConnectionString))
{
    throw new InvalidOperationException(
        "Redis connection string is missing.");
}

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(redisConnectionString));

builder.Services.AddScoped<IOtpStore, RedisOtpStore>();
builder.Services.AddScoped<IOtpService, OtpService>();

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("otp", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode =
            StatusCodes.Status429TooManyRequests;

        await context.HttpContext.Response.WriteAsJsonAsync(
            new { message = "Too many OTP requests. Please try again later." },
            cancellationToken);
    };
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

builder.Services.AddOptions<WhatsAppSettings>()
    .Bind(builder.Configuration.GetSection("WhatsApp"))
    .Validate(
        settings => Uri.TryCreate(
            settings.BaseUrl,
            UriKind.Absolute,
            out _),
        "WhatsApp BaseUrl must be an absolute URL.")
    .Validate(
        settings => System.Text.RegularExpressions.Regex.IsMatch(
            settings.ApiVersion,
            @"^v\d+\.\d+$"),
        "WhatsApp ApiVersion must look like v23.0.")
    .Validate(
        settings => !string.IsNullOrWhiteSpace(settings.PhoneNumberId),
        "WhatsApp PhoneNumberId is not configured.")
    .Validate(
        settings => !string.IsNullOrWhiteSpace(settings.AccessToken),
        "WhatsApp AccessToken is not configured.")
    .Validate(
        settings => !string.IsNullOrWhiteSpace(settings.TemplateName),
        "WhatsApp TemplateName is not configured.")
    .ValidateOnStart();

builder.Services.AddHttpClient<IWhatsAppService, WhatsAppService>(
    (serviceProvider, client) =>
    {
        var settings = serviceProvider
            .GetRequiredService<IOptions<WhatsAppSettings>>()
            .Value;

        client.BaseAddress = new Uri(
            settings.BaseUrl.TrimEnd('/') + "/");
    });

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>()
    ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
    .ToArray()
    ?? [];

if (allowedOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("Frontend", policy =>
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });
}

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
    try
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
    }
    catch (Exception exception)
    {
        app.Logger.LogError(exception, "Database health check failed.");

        return Results.Json(
            new { message = "Database is unavailable." },
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

// Configure HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

if (allowedOrigins.Length > 0)
{
    app.UseCors("Frontend");
}

app.UseRateLimiter();
app.Use(async (context, next) =>
{
    var request = context.Request;
    var auth = request.Path.StartsWithSegments("/api/auth");
    if (auth) context.Response.Headers.CacheControl = "no-store";
    if ((auth || request.Cookies.ContainsKey(BrowserSession.Access)) &&
        !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !HttpMethods.IsOptions(request.Method))
    {
        var origin = request.Headers.Origin.ToString();
        if (request.Headers["X-BookNPlay"] != "1" ||
            (origin.Length > 0 && !allowedOrigins.Contains(origin) && origin != $"{request.Scheme}://{request.Host}"))
        {
            context.Response.StatusCode = 403;
            return;
        }
    }
    await next();
});
app.UseAuthentication();
app.UseAuthorization();


app.MapControllers();
app.MapJwtAuthEndpoints(app.Environment, app.Configuration.GetValue<bool>("Auth:EnableDevToken"));
app.MapHub<NotificationHub>("/hubs/notifications");

app.Run();

public partial class Program { }
