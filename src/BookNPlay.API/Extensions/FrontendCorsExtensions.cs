namespace BookNPlay.API.Extensions;

public static class FrontendCorsExtensions
{
    public static IServiceCollection AddFrontendCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var allowedOrigins = GetAllowedOrigins(configuration);

        if (allowedOrigins.Length > 0)
        {
            services.AddCors(options =>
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

        return services;
    }

    public static WebApplication UseFrontendCors(this WebApplication app)
    {
        if (GetAllowedOrigins(app.Configuration).Length > 0)
        {
            app.UseCors("Frontend");
        }

        return app;
    }

    internal static string[] GetAllowedOrigins(IConfiguration configuration)
    {
        return configuration.GetSection("Cors:AllowedOrigins")
            .Get<string[]>()
            ?.Where(origin => !string.IsNullOrWhiteSpace(origin))
            .ToArray()
            ?? [];
    }
}
