using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.DTOs
{
    public class AcceptOwnerInvitationRequest
    {
        public string Token { get; set; } = string.Empty;
        public string BusinessName { get; set; } = string.Empty;
        public string? TradeLicenseNumber { get; set; }
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
    }
}
 