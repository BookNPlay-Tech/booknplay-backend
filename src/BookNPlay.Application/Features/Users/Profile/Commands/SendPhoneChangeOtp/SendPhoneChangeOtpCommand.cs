using BookNPlay.Application.Features.Otp.DTOs;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.SendPhoneChangeOtp;

public sealed record SendPhoneChangeOtpCommand(string PhoneNumber) : IRequest<OtpResponse>;