using BookNPlay.API.Features.Authentication.Extensions;

namespace BookNPlay.API.Extensions;

public static class ApiPipelineExtensions
{
    public static WebApplication UseBookNPlayPipeline(this WebApplication app)
    {
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        if (!app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
        }

        app.UseFrontendCors();
        app.UseRateLimiter();
        app.UseBrowserRequestGuard();
        app.UseAuthentication();
        app.UseAuthorization();

        return app;
    }
}
