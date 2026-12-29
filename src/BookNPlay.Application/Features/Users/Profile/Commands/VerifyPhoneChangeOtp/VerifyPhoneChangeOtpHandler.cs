using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Common.Interfaces.Authentication;
using BookNPlay.Application.Features.Otp.DTOs;
using BookNPlay.Application.Features.Otp.Interfaces;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using BookNPlay.Domain.Enums.Identity;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.VerifyPhoneChangeOtp;

public sealed class VerifyPhoneChangeOtpHandler
    : IRequestHandler<VerifyPhoneChangeOtpCommand, OtpResponse>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IOtpService _otpService;
    private readonly IUserRepository _userRepository;

    public VerifyPhoneChangeOtpHandler(
        ICurrentUserService currentUserService,
        IOtpService otpService,
        IUserRepository userRepository)
    {
        _currentUserService = currentUserService;
        _otpService = otpService;
        _userRepository = userRepository;
    }

    public async Task<OtpResponse> Handle(
        VerifyPhoneChangeOtpCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId;
        var phoneNumber = request.PhoneNumber.Trim();

        var otpRequest = new VerifyOtpRequest(
            phoneNumber,
            request.Otp,
            OtpPurpose.PhoneChange,
            userId.ToString());

        var verificationResult = await _otpService.VerifyOtpAsync(
            otpRequest,
            cancellationToken);

        if (!verificationResult.Success)
            return verificationResult;

        var updateResult = await _userRepository.UpdatePhoneNumberAsync(
            userId,
            phoneNumber,
            cancellationToken);

        if (!updateResult.UserFound)
            throw new NotFoundException("User profile not found.");

        if (!updateResult.PhoneNumberUpdated)
            throw new ConflictException("This phone number is already registered.");

        return new OtpResponse(
            true,
            "Phone number updated and verified successfully.");
    }
}