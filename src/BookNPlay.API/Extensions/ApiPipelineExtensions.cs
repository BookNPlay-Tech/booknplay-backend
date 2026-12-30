using BookNPlay.API.Features.Authentication.Extensions;
using BookNPlay.API.Middlewares;

namespace BookNPlay.API.Extensions;

public static class ApiPipelineExtensions
{
    public static WebApplication UseBookNPlayPipeline(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwaggerDocumentation();
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
        }

        app.UseFrontendCors();
        app.UseMiddleware<GlobalExceptionMiddleware>();
        app.UseRateLimiter();
        app.UseBrowserRequestGuard();
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }
}
