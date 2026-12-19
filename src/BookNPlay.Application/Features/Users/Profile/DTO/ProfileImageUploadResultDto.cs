public sealed record ProfileImageUploadResultDto(
    string ImageUrl,
    string Message = "Profile image uploaded successfully."
);