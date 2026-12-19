using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Common.Interfaces.Authentication;
using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using BookNPlay.Application.Common.Models;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;

public sealed class UpdateUserProfileHandler : IRequestHandler<UpdateUserProfileCommand, ApiResponse<UserProfileDto>>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    public UpdateUserProfileHandler(ICurrentUserService currentUserService, IUserRepository userRepository)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
    }

    public async Task<ApiResponse<UserProfileDto>> Handle(UpdateUserProfileCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId;
        var updatedProfile = await _userRepository.UpdateProfileAsync(userId, request, cancellationToken);
        if (updatedProfile is null)
        {
            throw new NotFoundException("User profile not found.");
        }

        return new ApiResponse<UserProfileDto>(true, "Profile updated successfully.", updatedProfile);
    }
}