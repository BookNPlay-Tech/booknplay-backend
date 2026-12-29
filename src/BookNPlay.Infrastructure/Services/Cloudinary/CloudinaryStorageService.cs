using BookNPlay.Application.Common.Interfaces;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;

namespace BookNPlay.Infrastructure.Features.Users.Profile.Cloudinary;

public sealed class CloudinaryStorageService : IImageStorageService
{
    private readonly CloudinaryDotNet.Cloudinary _cloudinary;
    public CloudinaryStorageService(CloudinaryDotNet.Cloudinary cloudinary)
    {
        _cloudinary = cloudinary;
    }

    public async Task<BookNPlay.Application.Common.Interfaces.ImageUploadResult> UploadAsync(Stream fileStream, string fileName, string folder, CancellationToken cancellationToken = default)
    {
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = folder
        };

        var result = await _cloudinary.UploadAsync(uploadParams, cancellationToken);
        if (result.Error != null)
        {
            throw new InvalidOperationException($"Cloudinary upload failed: {result.Error.Message}");
        }

        return new BookNPlay.Application.Common.Interfaces.ImageUploadResult(result.SecureUrl.ToString(), result.PublicId);
    }

    public async Task DeleteAsync(string publicId, CancellationToken cancellationToken = default)
    {
        var deletionParams = new DeletionParams(publicId)
        {
            ResourceType = ResourceType.Image
        };

        var result = await _cloudinary.DestroyAsync(deletionParams);
        if (result.Error != null)
        {
            throw new InvalidOperationException($"Cloudinary deletion failed: {result.Error.Message}");
        }
    }
}