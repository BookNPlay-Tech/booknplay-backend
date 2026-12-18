using BookNPlay.API.Extensions;
var builder = WebApplication.CreateBuilder(args);
builder.AddBookNPlayServices();

var app = builder.Build();

{
    return;
}

app.UseBookNPlayPipeline();
app.MapBookNPlayEndpoints();

app.Run();

public partial class Program { }
