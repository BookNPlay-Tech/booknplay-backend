namespace BookNPlay.Application.Common.Interfaces;

public interface IImageStorageService
{
    Task<ImageUploadResult> UploadAsync(Stream fileStream, string fileName, string folder, CancellationToken cancellationToken = default);
    Task DeleteAsync(string publicId, CancellationToken cancellationToken = default);
}

public sealed record ImageUploadResult(string ImageUrl, string PublicId);