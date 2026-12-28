using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Domain.Constants.Identity;
using BookNPlay.Domain.Enums.Identity;
using BookNPlay.Infrastructure.Database;
using Microsoft.Extensions.Logging;

namespace BookNPlay.Infrastructure.Features.Authentication.Google;

public sealed class GoogleUserProvisioner : IGoogleUserProvisioner
{
    private const string PlayerRoleCode = "PLAYER";

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<GoogleUserProvisioner> _logger;

    public GoogleUserProvisioner(
        IDbConnectionFactory connectionFactory,
        ILogger<GoogleUserProvisioner> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<GoogleLoginResult> FindOrCreateUserAsync(
        GoogleUserInfo googleUser,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(googleUser);

        if (string.IsNullOrWhiteSpace(googleUser.Subject))
        {
            throw new ArgumentException(
                "Google subject is required.",
                nameof(googleUser));
        }

        var provider = LoginProviders.Google;
        var subject = GoogleUserMapper.Truncate(
            googleUser.Subject,
            GoogleUserMapper.ProviderSubjectMaxLength);
        var providerEmail = GoogleUserMapper.TruncateNullable(
            googleUser.Email,
            GoogleUserMapper.EmailMaxLength);
        var email = googleUser.EmailVerified
            ? GoogleUserMapper.TruncateNullable(
                googleUser.Email,
                GoogleUserMapper.EmailMaxLength)
            : null;
        var normalizedEmail = GoogleUserMapper.NormalizeEmail(email);
        var pictureUrl = GoogleUserMapper.TruncateNullable(
            googleUser.PictureUrl,
            GoogleUserMapper.ProfileImagePathMaxLength);

        await using var connection =
            await _connectionFactory.CreateConnectionAsync();
        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        var existing = await GoogleUserRepository.FindByExternalLoginAsync(
            connection,
            transaction,
            provider,
            subject,
            cancellationToken);

        if (existing is not null)
        {
            if (!existing.IsDeleted)
            {
                await GoogleUserRepository.TouchUserAsync(
                    connection,
                    transaction,
                    existing.UserId,
                    pictureUrl,
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return GoogleUserMapper.Map(existing, isNewUser: false);
        }

        if (normalizedEmail is not null)
        {
            existing = await GoogleUserRepository.FindByNormalizedEmailAsync(
                connection,
                transaction,
                normalizedEmail,
                cancellationToken);

            if (existing is not null)
            {
                var mapped = GoogleUserMapper.Map(existing, isNewUser: false);
                if (mapped.AccountStatus != AccountStatus.Active)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return mapped;
                }

                var challenge = GoogleLinkChallenges.CreateToken();
                await GoogleUserRepository.CreateLinkChallengeAsync(
                    connection,
                    transaction,
                    existing.UserId,
                    provider,
                    subject,
                    providerEmail,
                    GoogleLinkChallenges.Hash(challenge),
                    cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                return mapped with
                {
                    LinkRequired = true,
                    LinkChallengeId = challenge
                };
            }
        }

        var roleId = await GoogleUserRepository.GetRoleIdAsync(
            connection,
            transaction,
            PlayerRoleCode,
            cancellationToken);

        var fullName = GoogleUserMapper.ResolveFullName(googleUser);
        var userId = await GoogleUserRepository.CreateUserAsync(
            connection,
            transaction,
            roleId,
            fullName,
            email,
            normalizedEmail,
            pictureUrl,
            cancellationToken);

        await GoogleUserRepository.CreateProfileAsync(
            connection,
            transaction,
            userId,
            cancellationToken);

        await GoogleUserRepository.CreateAuthProviderAsync(
            connection,
            transaction,
            userId,
            provider,
            subject,
            null,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Created user {UserId} from Google login.",
            userId);

        return new GoogleLoginResult(
            userId,
            fullName,
            email,
            PlayerRoleCode,
            AccountStatus.Active,
            IsNewUser: true);
    }
}
