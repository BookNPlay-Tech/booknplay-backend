using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.DTOs
{
    public class OwnerInvitationResponse
    {
        public long InvitationId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? BusinessName { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTimeOffset ExpiresAt { get; set; }
        public string InviteLink { get; set; } = string.Empty;
    }
}
