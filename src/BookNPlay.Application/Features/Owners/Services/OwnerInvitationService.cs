using BookNPlay.Application.Features.Owners.DTOs;
using BookNPlay.Application.Features.Owners.Interfaces;
using BookNPlay.Domain.Entities.Owners;
using BookNPlay.Domain.Enums.Owners;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Services
{
    public class OwnerInvitationService : IOwnerInvitationService
    {
        private readonly IOwnerInvitationRepository _invitationRepository;

        public OwnerInvitationService(IOwnerInvitationRepository invitationRepository)
        {
            _invitationRepository = invitationRepository;
        }

        public async Task<OwnerInvitationResponse> CreateInvitationAsync(Guid invitedByUserId,
            CreateOwnerInvitationRequest request, string inviteBaseUrl)
        {
            var email = request.Email.Trim();
            var normalizedEmail = email.ToUpperInvariant();

            var pending = await _invitationRepository.GetPendingByNormalizedEmailAsync(normalizedEmail);
            if (pending is not null)
            {
                if (pending.ExpiresAt > DateTimeOffset.UtcNow)
                {
                    throw new InvalidOperationException("An active invitation already exists for this email.");
                }

                await _invitationRepository.ExpireAsync(pending.Id);
            }

            var alreadyOwner = await _invitationRepository.IsEmailRegisteredAsOwnerAsync(normalizedEmail);
            if (alreadyOwner)
            {
                throw new InvalidOperationException("This email is already registered as an owner.");
            }

            var rawToken = GenerateToken();
            var invitation = new OwnerInvitation
            {
                Email = email,
                NormalizedEmail = normalizedEmail,
                BusinessName = request.BusinessName?.Trim(),
                TokenHash = HashToken(rawToken),
                Status = OwnerInvitationStatus.Pending,
                InvitedBy = invitedByUserId,
                InvitedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddHours(request.ExpiresInHours is > 0 ? 
                request.ExpiresInHours.Value : 72)
            };

            invitation.Id = await _invitationRepository.CreateAsync(invitation);

            var baseUrl = string.IsNullOrWhiteSpace(inviteBaseUrl)
                ? "https://app.booknplay.local/owner/register"
                : inviteBaseUrl.TrimEnd('/');

            return new OwnerInvitationResponse
            {
                InvitationId = invitation.Id,
                Email = invitation.Email,
                BusinessName = invitation.BusinessName,
                Status = invitation.Status.ToString(),
                ExpiresAt = invitation.ExpiresAt,
                InviteLink = $"{baseUrl}?token={Uri.EscapeDataString(rawToken)}"
            };
        }

        public async Task<long> AcceptInvitationAsync(Guid userId, string? userEmail, 
            AcceptOwnerInvitationRequest request)
        {
            if (string.IsNullOrWhiteSpace(userEmail))
            {
                throw new InvalidOperationException("Authenticated user email is required.");
            }

            var invitation = await _invitationRepository.GetByTokenHashAsync(HashToken(request.Token));
            if (invitation is null)
            {
                throw new KeyNotFoundException("Invitation not found.");
            }

            if (invitation.Status != OwnerInvitationStatus.Pending)
            {
                throw new InvalidOperationException("Invitation is not active.");
            }

            if (invitation.ExpiresAt <= DateTimeOffset.UtcNow)
            {
                throw new InvalidOperationException("Invitation has expired.");
            }

            var normalizedUserEmail = userEmail.Trim().ToUpperInvariant();
            if (!string.Equals(invitation.NormalizedEmail, normalizedUserEmail, StringComparison.Ordinal))
            {
                throw new UnauthorizedAccessException("This invitation was issued to a different email.");
            }

            return await _invitationRepository.AcceptAsync(
                invitation,
                userId,
                request.BusinessName.Trim(),
                request.TradeLicenseNumber,
                request.ContactEmail ?? invitation.Email,
                request.ContactPhone);
        }

        private static string GenerateToken()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
        }

        private static string HashToken(string token)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(bytes);
        }
    }
}
