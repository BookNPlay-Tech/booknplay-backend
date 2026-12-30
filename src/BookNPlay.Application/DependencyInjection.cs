using BookNPlay.Application.Features.Owners.Interfaces;
using BookNPlay.Application.Features.Owners.Mappings;
using BookNPlay.Application.Features.Owners.Services;
using BookNPlay.Application.Features.Owners.Validators;
﻿using BookNPlay.Application.Features.Handlers.Interfaces;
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
            services.AddAutoMapper(cfg => { }, typeof(OwnerMappingProfile).Assembly);
           

            services.AddScoped<IOwnerService, OwnerService>();
            services.AddScoped<IOwnerInvitationService, OwnerInvitationService>();
            services.AddScoped<IHandlerService, HandlerService>();
            services.AddScoped<IHandlerOperationsService, HandlerOperationsService>();

            return services;
        }
    }
}
