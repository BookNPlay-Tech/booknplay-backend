using AutoMapper;
using BookNPlay.Application.Features.Owners.DTOs;
using BookNPlay.Domain.Entities.Owners;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Mappings
{
    public class OwnerMappingProfile : Profile
    {
        public OwnerMappingProfile()
        {
            CreateMap<TurfOwner, OwnerProfileResponse>();
      

            CreateMap<UpdateOwnerProfileRequest, TurfOwner>()
                    .ForMember(dest => dest.Id, opt => opt.Ignore())
                    .ForMember(dest => dest.UserId, opt => opt.Ignore())
                    .ForMember(dest => dest.Status, opt => opt.Ignore())
                    .ForMember(dest => dest.SubmittedAt, opt => opt.Ignore())
                    .ForMember(dest => dest.ReviewedAt, opt => opt.Ignore())
                    .ForMember(dest => dest.ReviewedBy, opt => opt.Ignore())
                    .ForMember(dest => dest.RejectionReason, opt => opt.Ignore())
                    .ForMember(dest => dest.CreatedAt, opt => opt.Ignore())
                    .ForMember(dest => dest.UpdatedAt, opt => opt.Ignore());
        }
    }
}
