using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Application.Features.Handlers.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BookNPlay.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
            services.AddScoped<IHandlerService, HandlerService>();

            return services;
        }
    }
}
