using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Domain.Enums.Identity;
using BookNPlay.Infrastructure.Features.Authentication.Google.Models;

namespace BookNPlay.Infrastructure.Features.Authentication.Google;

internal static class GoogleUserMapper
{
    public const int FullNameMaxLength = 150;
    public const int EmailMaxLength = 256;
    public const int ProviderSubjectMaxLength = 255;
    public const int ProfileImagePathMaxLength = 500;

    public static GoogleLoginResult Map(
        GoogleUserRecord user,
        bool isNewUser)
    {
        var accountStatus = user.IsDeleted
            ? AccountStatus.Deactivated
            : Enum.TryParse<AccountStatus>(
                user.AccountStatus,
                ignoreCase: true,
                out var parsedStatus)
                ? parsedStatus
                : AccountStatus.Deactivated;

        return new GoogleLoginResult(
            user.UserId,
            user.FullName,
            user.Email,
            user.RoleCode,
            accountStatus,
            isNewUser);
    }

    public static string ResolveFullName(GoogleUserInfo googleUser)
    {
        if (!string.IsNullOrWhiteSpace(googleUser.Name))
        {
            return Truncate(googleUser.Name, FullNameMaxLength);
        }

        if (!string.IsNullOrWhiteSpace(googleUser.Email))
        {
            var separatorIndex = googleUser.Email.IndexOf('@');

            if (separatorIndex > 0)
            {
                return Truncate(
                    googleUser.Email[..separatorIndex],
                    FullNameMaxLength);
            }
        }

        return "Player";
    }

    public static string? NormalizeEmail(string? email)
    {
        var trimmed = TrimToNull(email);

        return trimmed is null
            ? null
            : Truncate(trimmed.ToLowerInvariant(), EmailMaxLength);
    }

    public static string Truncate(string? value, int maxLength)
    {
        var trimmed = TrimToNull(value);

        if (trimmed is null)
        {
            return string.Empty;
        }

        return trimmed.Length <= maxLength
            ? trimmed
            : trimmed[..maxLength];
    }

    public static string? TruncateNullable(string? value, int maxLength)
    {
        var trimmed = TrimToNull(value);

        if (trimmed is null)
        {
            return null;
        }

        return trimmed.Length <= maxLength
            ? trimmed
            : trimmed[..maxLength];
    }

    private static string? TrimToNull(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
