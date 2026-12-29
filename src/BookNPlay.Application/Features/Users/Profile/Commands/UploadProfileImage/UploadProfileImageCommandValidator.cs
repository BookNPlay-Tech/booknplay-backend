using FluentValidation;

namespace BookNPlay.Application.Features.Users.Profile.Commands.UploadProfileImage;

public sealed class UploadProfileImageCommandValidator
    : AbstractValidator<UploadProfileImageCommand>
{
    private const long MaxFileSize = 5 * 1024 * 1024;

    private static readonly string[] AllowedContentTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    public UploadProfileImageCommandValidator()
    {
        RuleFor(x => x.FileStream)
            .NotNull()
            .Must(stream => stream != null && stream.CanRead)
            .WithMessage("A valid image file is required.");

        RuleFor(x => x.FileName)
            .NotEmpty()
            .MaximumLength(255);

        RuleFor(x => x.ContentType)
            .Must(type => AllowedContentTypes.Contains(type))
            .WithMessage("Only JPEG, PNG and WebP images are allowed.");

        RuleFor(x => x.FileSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(MaxFileSize)
            .WithMessage("Image size must be between 1 byte and 5 MB.");
    }
}