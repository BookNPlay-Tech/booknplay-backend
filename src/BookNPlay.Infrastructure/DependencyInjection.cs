using BookNPlay.Application.Common.Interfaces;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Application.Features.Authentication.Google.Settings;
using BookNPlay.Application.Features.Authentication.Jwt.Interfaces;
using BookNPlay.Application.Features.Authentication.Jwt.Settings;
using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Infrastructure.Features.Authentication.Google;
using BookNPlay.Infrastructure.Features.Authentication.Jwt;
using BookNPlay.Infrastructure.Features.Handlers;
using BookNPlay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BookNPlay.Application.Features.SportFormats.Interfaces;
using BookNPlay.Application.Features.Sports.Interfaces;
using BookNPlay.Infrastructure.Features.SportFormats;
using BookNPlay.Infrastructure.Features.Sports;

namespace BookNPlay.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("Database connection string 'DefaultConnection' is missing or empty.");
            }

            services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

            services.Configure<JwtSettings>(configuration.GetSection(JwtSettings.SectionName));
            services.AddScoped<IJwtTokenService, JwtTokenService>();

            services.Configure<GoogleSettings>(configuration.GetSection(GoogleSettings.SectionName));
            services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
            services.AddScoped<IGoogleUserProvisioner, GoogleUserProvisioner>();
            services.AddScoped<IGoogleAccountLinker, GoogleAccountLinker>();


            services.AddScoped<ISportRepository, SportRepository>();
            services.AddScoped<ISportFormatRepository, SportFormatRepository>();

            services.AddScoped<IHandlerRepository, HandlerRepository>();

            services.Configure<EmailSettings>(configuration.GetSection("Email"));
            services.AddScoped<IEmailService, EmailService>();

            services.AddScoped<IOwnerRepository, OwnerRepository>();
            services.AddScoped<IOwnerInvitationRepository, OwnerInvitationRepository>();

            return services;
        }
    }
}
