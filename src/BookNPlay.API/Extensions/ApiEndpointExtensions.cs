using BookNPlay.API.Features.Authentication.Endpoints;
using BookNPlay.API.Hubs;

namespace BookNPlay.API.Extensions;

public static class ApiEndpointExtensions
{
    public static WebApplication MapBookNPlayEndpoints(this WebApplication app)
    {
        app.MapDatabaseHealth();
        app.MapControllers();
        app.MapJwtAuthEndpoints(
            app.Environment,
            app.Configuration.GetValue<bool>("Auth:EnableDevToken"));
        app.MapHub<NotificationHub>("/hubs/notifications");

        return app;
    }
}
