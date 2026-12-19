
using BookNPlay.Application.Common.Interfaces;
using BookNPlay.Application.Common.Interfaces.Authentication;
using BookNPlay.Application.Common.Models;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using MediatR;

namespace BookNPlay.Application.Features.Users.Profile.Commands.DeleteProfileImage;

public sealed class DeleteProfileImageHandler: IRequestHandler<DeleteProfileImageCommand, ApiResponse<object>>
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IImageStorageService _imageStorageService;

    public DeleteProfileImageHandler(ICurrentUserService currentUserService, IUserRepository userRepository, IImageStorageService imageStorageService)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _imageStorageService = imageStorageService;
    }

    public async Task<ApiResponse<object>> Handle(DeleteProfileImageCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUserService.UserId;
        var result = await _userRepository.DeleteProfileImageAsync(userId, cancellationToken);
        if (!result.UserFound)
        {
            throw new KeyNotFoundException("User profile not found.");
        }

        if (!string.IsNullOrWhiteSpace(result.OldPublicId))
        {
            await _imageStorageService.DeleteAsync(result.OldPublicId, cancellationToken);
        }

        return new ApiResponse<object>(true,
            "Profile image deleted successfully.",null);
    }
}
