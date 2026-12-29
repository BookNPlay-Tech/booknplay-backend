using Microsoft.AspNetCore.Http;

namespace BookNPlay.API.Features.User.Requests;

public sealed class UploadProfileImageRequest
{
    public IFormFile File { get; set; } = null!;
}