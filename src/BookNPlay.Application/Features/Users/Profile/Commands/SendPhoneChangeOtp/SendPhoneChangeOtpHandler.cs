using BookNPlay.Application.Common.Interfaces.Authentication;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.SendPhoneChangeOtp;

public sealed class SendPhoneChangeOtpHandler
    : IRequestHandler<SendPhoneChangeOtpCommand, OtpResponse>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IOtpService _otpService;

    public SendPhoneChangeOtpHandler(
        ICurrentUserService currentUserService,
        IOtpService otpService)
    {
        _currentUserService = currentUserService;
        _otpService = otpService;
    }

    public async Task<OtpResponse> Handle(
        SendPhoneChangeOtpCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId;

        var otpRequest = new SendOtpRequest(
            request.PhoneNumber.Trim(),
            OtpPurpose.PhoneChange,
            userId.ToString());

        return await _otpService.SendOtpAsync(
            otpRequest,
            cancellationToken);
    }
}