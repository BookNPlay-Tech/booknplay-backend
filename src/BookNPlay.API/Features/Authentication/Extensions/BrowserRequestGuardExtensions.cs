using BookNPlay.API.Extensions;
using BookNPlay.API.Features.Authentication.Cookies;

namespace BookNPlay.API.Features.Authentication.Extensions;

public static class BrowserRequestGuardExtensions
{
    public static WebApplication UseBrowserRequestGuard(this WebApplication app)
    {
        var allowedOrigins = FrontendCorsExtensions.GetAllowedOrigins(app.Configuration);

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

        return app;
    }
}
