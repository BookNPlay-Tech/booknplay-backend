namespace BookNPlay.Application.Features.Users.Profile.DTOs;

public sealed record VerifyPhoneChangeRequest(string PhoneNumber, string Otp);