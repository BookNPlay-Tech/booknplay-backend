using BookNPlay.Application.Features.Owners.Interfaces;
using BookNPlay.Application.Features.Owners.Mappings;
using BookNPlay.Application.Features.Owners.Services;
using BookNPlay.Application.Features.Owners.Validators;
﻿using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Application.Features.Handlers.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using BookNPlay.Application.Features.SportFormats.Interfaces;
using BookNPlay.Application.Features.SportFormats.Services;
using BookNPlay.Application.Features.Sports.Interfaces;
using BookNPlay.Application.Features.Sports.Services;

namespace BookNPlay.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {

            services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
            services.AddScoped<ISportService, SportService>();
            services.AddScoped<ISportFormatService, SportFormatService>();


            services.AddAutoMapper(cfg => { }, typeof(OwnerMappingProfile).Assembly);
           

            services.AddScoped<IOwnerService, OwnerService>();
            services.AddScoped<IOwnerInvitationService, OwnerInvitationService>();
            services.AddScoped<IHandlerService, HandlerService>();


            return services;
        }
    }
}
