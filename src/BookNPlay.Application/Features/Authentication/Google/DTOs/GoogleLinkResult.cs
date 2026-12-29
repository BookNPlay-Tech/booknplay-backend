namespace BookNPlay.Application.Features.Authentication.Google.DTOs;

public enum GoogleLinkStatus
{
    Linked,
    InvalidChallenge,
    UserMismatch,
    IdentityAlreadyLinked,
    AccountInactive,
    UnverifiedEmail
}

public sealed record GoogleLinkResult(GoogleLinkStatus Status);
