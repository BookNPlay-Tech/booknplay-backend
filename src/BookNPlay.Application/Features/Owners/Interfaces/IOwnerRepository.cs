using BookNPlay.Domain.Entities.Owners;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Interfaces
{
    public interface IOwnerRepository
    {
        Task<long> CreateAsync(TurfOwner owner);
        Task<TurfOwner?> GetByUserIdAsync(Guid userId);
        Task<bool> ExistsByUserIdAsync(Guid userId);
        Task<bool> UpdateAsync(TurfOwner owner);
    }
}
