using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;

namespace BookNPlay.Application.Features.Users.Profile.Interfaces;

public interface IUserRepository
{
    Task<UserProfileDto?> GetProfileByIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<UserProfileDto?> UpdateProfileAsync(Guid userId, UpdateUserProfileCommand command,
        CancellationToken cancellationToken = default);
    Task<PhoneNumberUpdateResultDto> UpdatePhoneNumberAsync(Guid userId, string phoneNumber,
        CancellationToken cancellationToken = default);
    Task<ProfileImageUpdateResultDto> UpdateProfileImageAsync(Guid userId, string imageUrl, string publicId, 
        CancellationToken cancellationToken = default);
    Task<ProfileImageDeleteResultDto> DeleteProfileImageAsync(Guid userId, CancellationToken cancellationToken = default);
}