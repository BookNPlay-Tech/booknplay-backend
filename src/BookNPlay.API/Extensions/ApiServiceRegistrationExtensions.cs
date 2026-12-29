using BookNPlay.API.Features.Authentication.Extensions;
using BookNPlay.API.Features.Otp.Extensions;
using BookNPlay.API.Filters;
using BookNPlay.Application;
using BookNPlay.Infrastructure;
using BookNPlay.API.Services;
using BookNPlay.Application.Common.Interfaces.Authentication;

namespace BookNPlay.API.Extensions;

public static class ApiServiceRegistrationExtensions
{
    public static WebApplicationBuilder AddBookNPlayServices(
        this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var configuration = builder.Configuration;

        services.AddDatabaseServices(configuration);
        services.AddControllers(options =>
        {
            options.Filters.Add<FluentValidationFilter>();
        });
        
        services.AddApplication();
        services.AddInfrastructure(configuration);
        
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        
        services.AddJwtAuthentication(configuration);
        services.AddBrowserAuthenticationServices();
        services.AddSignalR();
        services.AddEndpointsApiExplorer();
        services.AddOtpServices(configuration);
        services.AddOtpRateLimiting();
        services.AddSwaggerDocumentation();
        services.AddOtpDelivery(configuration, builder.Environment);
        services.AddFrontendCors(configuration);

        return builder;
    }
}
