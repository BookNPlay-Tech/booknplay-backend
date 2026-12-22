using BookNPlay.API.Features.Authentication.Swagger;
using Microsoft.OpenApi;

namespace BookNPlay.API.Extensions;

public static class SwaggerExtensions
{
    public static WebApplication UseSwaggerDocumentation(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.CacheLifetime = null;
            options.UseRequestInterceptor(
                """
                function (request) {
                    if (!request.method || !request.url) return request;

                    const url = new URL(request.url, window.location.href);
                    if (url.origin === window.location.origin &&
                        !['GET', 'HEAD', 'OPTIONS'].includes(request.method.toUpperCase())) {
                        request.headers = request.headers || {};
                        request.headers['X-BookNPlay'] = '1';
                    }

                    return request;
                }
                """);
        });

        return app;
    }

    public static IServiceCollection AddSwaggerDocumentation(
        this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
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

            options.OperationFilter<BearerAuthorizationOperationFilter>();
        });

        return services;
    }
}
