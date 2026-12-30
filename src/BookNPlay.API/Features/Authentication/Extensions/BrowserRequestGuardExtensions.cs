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
                var missingHeader = request.Headers["X-BookNPlay"] != "1";
                var originNotAllowed = origin.Length > 0 &&
                    !allowedOrigins.Contains(origin) &&
                    origin != $"{request.Scheme}://{request.Host}";
                if (missingHeader || originNotAllowed)
                {
                    app.Logger.LogWarning(
                        "Browser request rejected: method={Method}, path={Path}, origin={Origin}, missingHeader={MissingHeader}, originNotAllowed={OriginNotAllowed}",
                        request.Method,
                        request.Path,
                        origin,
                        missingHeader,
                        originNotAllowed);

                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json; charset=utf-8";
                    await context.Response.WriteAsJsonAsync(
                        new
                        {
                            code = "browser_request_rejected",
                            message = "Reload the page and try again."
                        },
                        context.RequestAborted);
                    return;
                }
            }
            await next();
        });

        return app;
    }
}
