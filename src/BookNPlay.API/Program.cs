using BookNPlay.API.Extensions;

DotEnvLoader.Load();

var builder = WebApplication.CreateBuilder(args);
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
