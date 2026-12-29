namespace BookNPlay.Application.Features.Users.Profile.DTOs;

public sealed record PhoneNumberUpdateResultDto(
    bool UserFound,
    bool PhoneNumberUpdated);