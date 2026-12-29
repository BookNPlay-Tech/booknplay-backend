using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Common.Interfaces.Authentication;
using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Queries.GetMyProfile;

public sealed class GetMyProfileQueryHandler : IRequestHandler<GetMyProfileQuery, UserProfileDto>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;

    public GetMyProfileQueryHandler( ICurrentUserService currentUserService, IUserRepository userRepository)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
    }

    public async Task<UserProfileDto> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId;
        var profile = await _userRepository.GetProfileByIdAsync(userId, cancellationToken);
        if (profile is null)
        {
            throw new NotFoundException("User profile not found.");
        }

        return profile;
    }
}
