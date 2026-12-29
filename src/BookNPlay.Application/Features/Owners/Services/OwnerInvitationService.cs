using BookNPlay.Application.Common.Interfaces;
using BookNPlay.Application.Features.Owners.DTOs;
using BookNPlay.Application.Features.Owners.Interfaces;
using BookNPlay.Domain.Entities.Owners;
using BookNPlay.Domain.Enums.Owners;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace BookNPlay.Application.Features.Owners.Services
{
    public class OwnerInvitationService : IOwnerInvitationService
    {
        private readonly IOwnerInvitationRepository _invitationRepository;
        private readonly IEmailService _emailService;
        private readonly ILogger<OwnerInvitationService> _logger;

        public OwnerInvitationService(
            IOwnerInvitationRepository invitationRepository,
            IEmailService emailService,
            ILogger<OwnerInvitationService> logger)
        {
            _invitationRepository = invitationRepository;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<OwnerInvitationResponse> CreateInvitationAsync(Guid invitedByUserId,
            CreateOwnerInvitationRequest request, string inviteBaseUrl)
        {
            var email = request.Email.Trim();
            var normalizedEmail = email.ToUpperInvariant();

            var pending = await _invitationRepository.GetPendingByNormalizedEmailAsync(normalizedEmail);
            if (pending is not null)
            {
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
            var inviteLink = $"{baseUrl}?token={Uri.EscapeDataString(rawToken)}";

            try
            {
                await _emailService.SendEmailAsync(
                    invitation.Email,
                    "You're invited to BookNPlay as a Turf Owner",
                    BuildInviteEmailBody(invitation.BusinessName, inviteLink, invitation.ExpiresAt));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send owner invitation email to {Email} (invitationId={InvitationId}).", invitation.Email, invitation.Id);
                await _invitationRepository.MarkFailedAsync(invitation.Id);
                throw new InvalidOperationException($"Invitation email failed: {ex.Message}");
            }

            return new OwnerInvitationResponse
            {
                InvitationId = invitation.Id,
                Email = invitation.Email,
                BusinessName = invitation.BusinessName,
                Status = invitation.Status.ToString(),
                ExpiresAt = invitation.ExpiresAt,
                InviteLink = inviteLink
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

        private static string BuildInviteEmailBody(string? businessName, string inviteLink, DateTimeOffset expiresAt)
        {
            var businessLine = string.IsNullOrWhiteSpace(businessName)
                ? string.Empty
                : $"<p><strong>Business:</strong> {System.Net.WebUtility.HtmlEncode(businessName)}</p>";
            var expiry = expiresAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm 'UTC'");

            return $"""
                <div style="font-family:Arial,sans-serif;line-height:1.5;color:#111">
                  <h2>BookNPlay Owner Invitation</h2>
                  <p>You have been invited to register as a Turf Owner on BookNPlay.</p>
                  {businessLine}
                  <p><a href="{inviteLink}" style="display:inline-block;padding:10px 16px;background:#0b6b3a;color:#fff;text-decoration:none;border-radius:4px">Accept invitation</a></p>
                  <p>If the button doesn't work, copy this link:</p>
                  <p><a href="{inviteLink}">{inviteLink}</a></p>
                  <p>This invitation expires on {expiry}.</p>
                </div>
                """;
        }
    }
}
