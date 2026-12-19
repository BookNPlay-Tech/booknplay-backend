using BookNPlay.Application.Features.Otp.DTOs;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.VerifyPhoneChangeOtp;

public sealed record VerifyPhoneChangeOtpCommand(string PhoneNumber, string Otp ) : IRequest<OtpResponse>;