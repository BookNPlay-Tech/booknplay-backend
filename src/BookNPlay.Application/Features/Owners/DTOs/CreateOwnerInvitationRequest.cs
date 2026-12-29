using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.DTOs
{
    public class CreateOwnerInvitationRequest
    {
        public string Email { get; set; } = string.Empty;
        public string? BusinessName { get; set; }
        public int? ExpiresInHours { get; set; }
    }
}
