using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Application.Features.Authentication.Google.Settings;
using BookNPlay.Application.Features.Authentication.Jwt.Interfaces;
using BookNPlay.Application.Features.Authentication.Jwt.Settings;
using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using BookNPlay.Application.Common.Interfaces;
using BookNPlay.Infrastructure.Features.Authentication.Google;
using BookNPlay.Infrastructure.Features.Authentication.Jwt;
using BookNPlay.Infrastructure.Features.Handlers;
using BookNPlay.Infrastructure.Features.Users.Profile;
using BookNPlay.Infrastructure.Features.Users.Profile.Cloudinary;
using BookNPlay.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BookNPlay.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "Database connection string 'DefaultConnection' is missing or empty.");
            }

            // Database
            services.AddDbContext<AppDbContext>(
                options => options.UseNpgsql(connectionString));

            // Dapper PostgreSQL DataSource
            services.AddSingleton(
                NpgsqlDataSource.Create(connectionString));

            // User Profile Repository
            services.AddScoped<IUserRepository, UserRepository>();

            // Cloudinary Settings
            services.Configure<CloudinarySettings>(
                configuration.GetSection(CloudinarySettings.SectionName));

            // Cloudinary Client
            services.AddSingleton<CloudinaryDotNet.Cloudinary>(serviceProvider =>
            {
                var settings = serviceProvider
                    .GetRequiredService<
                        Microsoft.Extensions.Options.IOptions<CloudinarySettings>>()
                    .Value;

                if (string.IsNullOrWhiteSpace(settings.CloudName))
                {
                    throw new InvalidOperationException(
                        "Cloudinary CloudName is missing. Check .env configuration.");
                }

                if (string.IsNullOrWhiteSpace(settings.ApiKey) ||
                    string.IsNullOrWhiteSpace(settings.ApiSecret))
                {
                    throw new InvalidOperationException(
                        "Cloudinary API credentials are missing.");
                }

                var account = new CloudinaryDotNet.Account(
                    settings.CloudName,
                    settings.ApiKey,
                    settings.ApiSecret);

                return new CloudinaryDotNet.Cloudinary(account);
            });

            // Shared Image Storage Service
            services.AddScoped<IImageStorageService, CloudinaryStorageService>();

            // JWT
            services.Configure<JwtSettings>(
                configuration.GetSection(JwtSettings.SectionName));

            services.AddScoped<IJwtTokenService, JwtTokenService>();

            // Google Authentication
            services.Configure<GoogleSettings>(
                configuration.GetSection(GoogleSettings.SectionName));

            services.AddScoped<IGoogleTokenValidator, GoogleTokenValidator>();
            services.AddScoped<IGoogleUserProvisioner, GoogleUserProvisioner>();
            services.AddScoped<IGoogleAccountLinker, GoogleAccountLinker>();

            // Handlers
            services.AddScoped<IHandlerRepository, HandlerRepository>();

            return services;
        }
    }
}
