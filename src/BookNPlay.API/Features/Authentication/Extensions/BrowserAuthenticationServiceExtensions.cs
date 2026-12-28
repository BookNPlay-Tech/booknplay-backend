using BookNPlay.API.Features.Authentication.Cookies;
using BookNPlay.Application.Features.Authentication.Login;
using BookNPlay.Application.Features.Authentication.Sessions;
using BookNPlay.Infrastructure.Features.Authentication.Login;
using BookNPlay.Infrastructure.Features.Authentication.Sessions;
using Microsoft.AspNetCore.Identity;

namespace BookNPlay.API.Features.Authentication.Extensions;

public static class BrowserAuthenticationServiceExtensions
{
    public static IServiceCollection AddBrowserAuthenticationServices(
        this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IAccounts, Accounts>();
        services.AddScoped<ILoginChallenges, RedisLoginChallenges>();
        services.AddScoped<ISessionStore, SessionStore>();
        services.AddScoped<IBrowserSession, BrowserSession>();
        services.AddScoped<IPasswordHasher<string>, PasswordHasher<string>>();
        services.Configure<PasswordHasherOptions>(options => options.IterationCount = 210000);

        return services;
    }
}
