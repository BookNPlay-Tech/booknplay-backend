using BookNPlay.Domain.Enums.Owners;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNPlay.Application.Features.Owners.DTOs
{
    public class OwnerProfileResponse
    {
        public long Id { get; set; }

        public Guid UserId { get; set; }

        public string BusinessName { get; set; } = string.Empty;

        public string? TradeLicenseNumber { get; set; }

        public string? ContactEmail { get; set; }

        public string? ContactPhone { get; set; }

        public TurfOwnerStatus Status { get; set; }

        public DateTimeOffset? SubmittedAt { get; set; }

        public DateTimeOffset? ReviewedAt { get; set; }

        public string? RejectionReason { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? UpdatedAt { get; set; }
    }
}
