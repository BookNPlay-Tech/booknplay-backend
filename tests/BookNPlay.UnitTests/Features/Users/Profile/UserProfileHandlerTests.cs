using BookNPlay.Application.Common.Exceptions;
using BookNPlay.Application.Common.Interfaces;
using BookNPlay.Application.Common.Interfaces.Authentication;
using BookNPlay.Application.Features.Users.Profile.Commands.DeleteProfileImage;
using BookNPlay.Application.Features.Users.Profile.Commands.UpdateUserProfile;
using BookNPlay.Application.Features.Users.Profile.Commands.UploadProfileImage;
using BookNPlay.Application.Features.Users.Profile.DTOs;
using BookNPlay.Application.Features.Users.Profile.Interfaces;
using BookNPlay.Application.Features.Users.Profile.Queries.GetMyProfile;

namespace BookNPlay.UnitTests.Features.Users.Profile;

public sealed class UserProfileHandlerTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly FakeCurrentUserService _currentUser;
    private readonly FakeUserRepository _repository;
    private readonly FakeImageStorageService _imageStorage;

    public UserProfileHandlerTests()
    {
        _currentUser = new FakeCurrentUserService(_userId);
        _repository = new FakeUserRepository();
        _imageStorage = new FakeImageStorageService();
    }

    [Fact]
    public async Task GetMyProfile_ExistingUser_ReturnsProfile()
    {
        var expectedProfile = new UserProfileDto
        {
            Id = _userId,
            FullName = "Test User",
            UserName = "testuser",
            City = "Abu Dhabi"
        };

        _repository.Profile = expectedProfile;

        var handler = new GetMyProfileQueryHandler(
            _currentUser,
            _repository);

        var result = await handler.Handle(
            new GetMyProfileQuery(),
            CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(_userId, result.Id);
        Assert.Equal("Test User", result.FullName);
        Assert.Equal(_userId, _repository.LastRequestedUserId);
    }

    [Fact]
    public async Task GetMyProfile_ProfileNotFound_ThrowsNotFoundException()
    {
        _repository.Profile = null;

        var handler = new GetMyProfileQueryHandler(
            _currentUser,
            _repository);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(
                new GetMyProfileQuery(),
                CancellationToken.None));
    }

    [Fact]
    public async Task UpdateProfile_ExistingUser_UpdatesCurrentUserProfile()
    {
        var expectedProfile = new UserProfileDto
        {
            Id = _userId,
            FullName = "Updated User",
            City = "Dubai"
        };

        _repository.ProfileToReturn = expectedProfile;

        var command = new UpdateUserProfileCommand(
            FullName: "Updated User",
            UserName: "updateduser",
            City: "Dubai",
            DateOfBirth: null,
            Bio: "Test bio",
            PreferredLanguage: "English",
            PreferredCity: "Dubai");

        var handler = new UpdateUserProfileHandler(
            _currentUser,
            _repository);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("Updated User", result.Data!.FullName);
        Assert.Equal(_userId, _repository.LastUpdatedUserId);
    }

    [Fact]
    public async Task UpdateProfile_ProfileNotFound_ThrowsNotFoundException()
    {
        _repository.ProfileToReturn = null;

        var command = new UpdateUserProfileCommand(
            "Test User",
            null,
            null,
            null,
            null,
            null,
            null);

        var handler = new UpdateUserProfileHandler(
            _currentUser,
            _repository);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            handler.Handle(command, CancellationToken.None));
    }

    [Fact]
    public void UpdateProfileValidator_EmptyFullName_IsInvalid()
    {
        var validator = new UpdateUserProfileValidator();

        var command = new UpdateUserProfileCommand(
            "",
            null,
            null,
            null,
            null,
            null,
            null);

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors,
            error => error.PropertyName == nameof(command.FullName));
    }

    [Fact]
    public void UpdateProfileValidator_FutureDateOfBirth_IsInvalid()
    {
        var validator = new UpdateUserProfileValidator();

        var command = new UpdateUserProfileCommand(
            "Test User",
            null,
            null,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            null,
            null,
            null);

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors,
            error => error.PropertyName == nameof(command.DateOfBirth));
    }

    [Fact]
    public async Task UploadProfileImage_ValidImage_UploadsAndUpdatesProfile()
    {
        _repository.ImageUpdateResult =
            new ProfileImageUpdateResultDto(
                UserFound: true,
                OldPublicId: null);

        var imageBytes = new byte[] { 1, 2, 3, 4 };
        await using var stream = new MemoryStream(imageBytes);

        var command = new UploadProfileImageCommand(
            stream,
            "profile.png",
            "image/png",
            imageBytes.Length);

        var handler = new UploadProfileImageHandler(
            _currentUser,
            _repository,
            _imageStorage);

        var result = await handler.Handle(
            command,
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("https://test.example/profile.png",
            result.Data!.ImageUrl);

        Assert.Equal(_userId, _repository.LastImageUpdatedUserId);
        Assert.True(_imageStorage.UploadWasCalled);
    }

    [Fact]
    public async Task UploadProfileImage_InvalidContentType_ThrowsException()
    {
        await using var stream = new MemoryStream(new byte[] { 1, 2, 3 });

        var command = new UploadProfileImageCommand(
            stream,
            "profile.exe",
            "application/octet-stream",
            3);

        var handler = new UploadProfileImageHandler(
            _currentUser,
            _repository,
            _imageStorage);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handler.Handle(command, CancellationToken.None));

        Assert.False(_imageStorage.UploadWasCalled);
    }

    [Fact]
    public async Task DeleteProfileImage_ExistingImage_DeletesStoredImage()
    {
        _repository.ImageDeleteResult =
            new ProfileImageDeleteResultDto(
                UserFound: true,
                OldImageUrl: "https://test.example/old.png",
                OldPublicId: "old-image-id");

        var handler = new DeleteProfileImageHandler(
            _currentUser,
            _repository,
            _imageStorage);

        var result = await handler.Handle(
            new DeleteProfileImageCommand(),
            CancellationToken.None);

        Assert.True(result.Success);
        Assert.Contains("old-image-id", _imageStorage.DeletedPublicIds);
        Assert.Equal(_userId, _repository.LastDeletedImageUserId);
    }

    // Test doubles

    private sealed class FakeCurrentUserService(Guid userId)
        : ICurrentUserService
    {
        public Guid UserId { get; } = userId;
    }

    private sealed class FakeUserRepository : IUserRepository
    {
        public UserProfileDto? Profile { get; set; }
        public UserProfileDto? ProfileToReturn { get; set; }

        public ProfileImageUpdateResultDto ImageUpdateResult { get; set; } =
            new(true, null);

        public ProfileImageDeleteResultDto ImageDeleteResult { get; set; } =
            new(true, null, null);

        public Guid? LastRequestedUserId { get; private set; }
        public Guid? LastUpdatedUserId { get; private set; }
        public Guid? LastImageUpdatedUserId { get; private set; }
        public Guid? LastDeletedImageUserId { get; private set; }

        public Task<UserProfileDto?> GetProfileByIdAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            LastRequestedUserId = userId;
            return Task.FromResult(Profile);
        }

        public Task<UserProfileDto?> UpdateProfileAsync(
            Guid userId,
            UpdateUserProfileCommand command,
            CancellationToken cancellationToken = default)
        {
            LastUpdatedUserId = userId;
            return Task.FromResult(ProfileToReturn);
        }

        public Task<PhoneNumberUpdateResultDto> UpdatePhoneNumberAsync(
            Guid userId,
            string phoneNumber,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(
                new PhoneNumberUpdateResultDto(true, true));
        }

        public Task<ProfileImageUpdateResultDto> UpdateProfileImageAsync(
            Guid userId,
            string imageUrl,
            string publicId,
            CancellationToken cancellationToken = default)
        {
            LastImageUpdatedUserId = userId;
            return Task.FromResult(ImageUpdateResult);
        }

        public Task<ProfileImageDeleteResultDto> DeleteProfileImageAsync(
            Guid userId,
            CancellationToken cancellationToken = default)
        {
            LastDeletedImageUserId = userId;
            return Task.FromResult(ImageDeleteResult);
        }
    }

    private sealed class FakeImageStorageService : IImageStorageService
    {
        public bool UploadWasCalled { get; private set; }
        public List<string> DeletedPublicIds { get; } = [];

        public Task<ImageUploadResult> UploadAsync(
            Stream fileStream,
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            UploadWasCalled = true;

            return Task.FromResult(
                new ImageUploadResult(
                    "https://test.example/profile.png",
                    "new-image-id"));
        }

        public Task DeleteAsync(
            string publicId,
            CancellationToken cancellationToken = default)
        {
            DeletedPublicIds.Add(publicId);
            return Task.CompletedTask;
        }
    }
}
