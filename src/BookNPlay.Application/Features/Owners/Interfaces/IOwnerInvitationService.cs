using BookNPlay.Application.Features.Owners.DTOs;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Interfaces
{
    public interface IOwnerInvitationService
    {
        Task<OwnerInvitationResponse> CreateInvitationAsync(Guid invitedByUserId, CreateOwnerInvitationRequest request, string inviteBaseUrl);
        Task<long> AcceptInvitationAsync(Guid userId, string? userEmail, AcceptOwnerInvitationRequest request);
    }
}
