using BookNPlay.Application.Features.Owners.DTOs;
using BookNPlay.Domain.Entities.Owners;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Interfaces
{
    public interface IOwnerService
    {
        Task<OwnerProfileResponse> GetOwnerProfileAsync(Guid userId);
        Task<bool> UpdateProfileAsync(Guid userId, UpdateOwnerProfileRequest request);
    }
}
