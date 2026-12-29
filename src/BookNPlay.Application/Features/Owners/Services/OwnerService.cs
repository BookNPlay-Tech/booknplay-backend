using AutoMapper;
using BookNPlay.Application.Features.Owners.DTOs;
using BookNPlay.Application.Features.Owners.Interfaces;
using BookNPlay.Domain.Entities.Owners;
using BookNPlay.Domain.Enums.Owners;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Services
{
    public class OwnerService : IOwnerService
    {
        private readonly IOwnerRepository _ownerRepository;
        private readonly IMapper _mapper;
        public OwnerService(IOwnerRepository ownerRepository, IMapper mapper)
        {
            _ownerRepository = ownerRepository;
            _mapper = mapper;
            
        }
        public async Task<OwnerProfileResponse> GetOwnerProfileAsync(Guid userId)
        {
            var owner = await _ownerRepository.GetByUserIdAsync(userId);
            if(owner == null)
            {
                throw new KeyNotFoundException("Owner not found");
            }

            return _mapper.Map<OwnerProfileResponse>(owner);



        }



        public async Task<bool> UpdateProfileAsync(Guid userId, UpdateOwnerProfileRequest request)
        {
            var owner = await _ownerRepository.GetByUserIdAsync(userId);

            if(owner == null)
            {
                throw new KeyNotFoundException("Turf owner not found");
            }

            _mapper.Map(request, owner);
            owner.UpdatedAt = DateTimeOffset.UtcNow;
            return await _ownerRepository.UpdateAsync(owner);
        }
    }
}
