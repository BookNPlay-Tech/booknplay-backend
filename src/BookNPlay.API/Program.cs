
using BookNPlay.API.Extensions;

using BookNPlay.API.Extensions;

var builder = WebApplication.CreateBuilder(args);

// Load .env from repository root
var envPath = Path.GetFullPath(
    Path.Combine(builder.Environment.ContentRootPath, "..", "..", ".env"));

if (File.Exists(envPath))
{
    DotNetEnv.Env.Load(envPath);
}

// Reload environment variables into ASP.NET Core configuration
builder.Configuration.AddEnvironmentVariables();

builder.AddBookNPlayServices();

var app = builder.Build();

if (app.RunMigrationCommand(args))
{
    return;
}

app.UseBookNPlayPipeline();

app.MapBookNPlayEndpoints();

app.Run();

public partial class Program { }
