using BookNPlay.Application.Common.Interfaces;
using BookNPlay.Application.Common.Interfaces.Authentication;
using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using MediatR;
using BookNPlay.Application.Common.Models;

namespace BookNPlay.Application.Features.Users.Profile.Commands.UploadProfileImage;

public sealed class UploadProfileImageHandler : IRequestHandler<UploadProfileImageCommand, ApiResponse<ProfileImageUploadResultDto>>
{
    private const long MaxFileSize = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedContentTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    private readonly ICurrentUserService _currentUserService;
    private readonly IUserRepository _userRepository;
    private readonly IImageStorageService _imageStorageService;

    public UploadProfileImageHandler(ICurrentUserService currentUserService, IUserRepository userRepository, IImageStorageService imageStorageService)
    {
        _currentUserService = currentUserService;
        _userRepository = userRepository;
        _imageStorageService = imageStorageService;
    }

    public async Task<ApiResponse<ProfileImageUploadResultDto>> Handle(UploadProfileImageCommand request, CancellationToken cancellationToken)
    {
        if (request.FileSize <= 0 || request.FileSize > MaxFileSize)
            throw new InvalidOperationException("Image size must be between 1 byte and 5 MB.");

        if (!AllowedContentTypes.Contains(request.ContentType))
            throw new InvalidOperationException("Only JPEG, PNG and WebP images are allowed.");

        if (request.FileStream.CanSeek && request.FileStream.Length != request.FileSize)
        {
            throw new InvalidOperationException("Invalid image file size.");
        }

        var userId = _currentUserService.UserId;
        var uploadedImage = await _imageStorageService.UploadAsync(
            request.FileStream, request.FileName, "booknplay/profile-images", cancellationToken);

        try
        {
            var updateResult = await _userRepository.UpdateProfileImageAsync(
                userId, uploadedImage.ImageUrl, uploadedImage.PublicId, cancellationToken);

            if (!updateResult.UserFound)
                throw new KeyNotFoundException("User profile not found.");

            if (!string.IsNullOrWhiteSpace(updateResult.OldPublicId))
            {
                try
                {
                    await _imageStorageService.DeleteAsync(updateResult.OldPublicId, cancellationToken);
                }
                catch
                {
                    // The new profile image is already saved.
                    // Old image cleanup can be retried separately.
                }
            }

            return new ApiResponse<ProfileImageUploadResultDto>(
    true,
    "Profile image uploaded successfully.",
    new ProfileImageUploadResultDto(uploadedImage.ImageUrl)
);
        }
        catch
        {
            // Remove the newly uploaded image if database update fails.
            try
            {
                await _imageStorageService.DeleteAsync(
    uploadedImage.PublicId,
    cancellationToken
);
            }
            catch
            {
                // Preserve the original exception.
            }

            throw;
        }
    }
}
