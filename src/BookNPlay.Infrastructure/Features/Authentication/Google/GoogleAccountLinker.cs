using BookNPlay.Application.Features.Authentication.Google.DTOs;
using BookNPlay.Application.Features.Authentication.Google.Interfaces;
using BookNPlay.Domain.Constants.Identity;
using BookNPlay.Domain.Enums.Identity;
using BookNPlay.Infrastructure.Database;
using Npgsql;

namespace BookNPlay.Infrastructure.Features.Authentication.Google;

public sealed class GoogleAccountLinker : IGoogleAccountLinker
{
    private readonly IDbConnectionFactory _connectionFactory;

    public GoogleAccountLinker(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<GoogleLinkResult> LinkAsync(
        Guid userId,
        string challengeId,
        GoogleUserInfo googleUser,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(googleUser);

        if (string.IsNullOrWhiteSpace(googleUser.Subject)
            || string.IsNullOrWhiteSpace(challengeId))
        {
            return new GoogleLinkResult(GoogleLinkStatus.InvalidChallenge);
        }

        if (!googleUser.EmailVerified
            || string.IsNullOrWhiteSpace(googleUser.Email))
        {
            return new GoogleLinkResult(GoogleLinkStatus.UnverifiedEmail);
        }

        var provider = LoginProviders.Google;
        var subject = GoogleUserMapper.Truncate(
            googleUser.Subject,
            GoogleUserMapper.ProviderSubjectMaxLength);
        var challengeHash = GoogleLinkChallenges.Hash(challengeId.Trim());

        await using var connection =
            await _connectionFactory.CreateConnectionAsync();
        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        var challenge = await GoogleUserRepository.FindLinkChallengeAsync(
            connection,
            transaction,
            challengeHash,
            cancellationToken);

        if (challenge is null
            || challenge.IsExpired
            || challenge.IsConsumed
            || !string.Equals(
                challenge.Provider,
                provider,
                StringComparison.Ordinal))
        {
            return new GoogleLinkResult(GoogleLinkStatus.InvalidChallenge);
        }

        if (challenge.UserId != userId)
        {
            return new GoogleLinkResult(GoogleLinkStatus.UserMismatch);
        }

        if (!string.Equals(
                challenge.ProviderUserId,
                subject,
                StringComparison.Ordinal))
        {
            return new GoogleLinkResult(GoogleLinkStatus.InvalidChallenge);
        }

        var targetUser = await GoogleUserRepository.FindByUserIdAsync(
            connection,
            transaction,
            userId,
            cancellationToken);

        if (targetUser is null
            || targetUser.IsDeleted
            || GoogleUserMapper.Map(targetUser, isNewUser: false).AccountStatus != AccountStatus.Active)
        {
            return new GoogleLinkResult(GoogleLinkStatus.AccountInactive);
        }

        var existing = await GoogleUserRepository.FindByExternalLoginAsync(
            connection,
            transaction,
            provider,
            subject,
            cancellationToken);

        if (existing is not null && existing.UserId != userId)
        {
            return new GoogleLinkResult(GoogleLinkStatus.IdentityAlreadyLinked);
        }

        if (existing is not null && existing.UserId == userId)
        {
            var alreadyLinkedConsumed = await GoogleUserRepository.ConsumeLinkChallengeAsync(
                connection,
                transaction,
                challenge.Id,
                cancellationToken);

            if (!alreadyLinkedConsumed)
            {
                return new GoogleLinkResult(GoogleLinkStatus.InvalidChallenge);
            }

            await transaction.CommitAsync(cancellationToken);
            return new GoogleLinkResult(GoogleLinkStatus.Linked);
        }

        var consumed = await GoogleUserRepository.ConsumeLinkChallengeAsync(
            connection,
            transaction,
            challenge.Id,
            cancellationToken);

        if (!consumed)
        {
            return new GoogleLinkResult(GoogleLinkStatus.InvalidChallenge);
        }

        try
        {
            await GoogleUserRepository.CreateAuthProviderAsync(
                connection,
                transaction,
                userId,
                provider,
                subject,
                null,
                cancellationToken);
        }
        catch (PostgresException exception) when (
            exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new GoogleLinkResult(GoogleLinkStatus.IdentityAlreadyLinked);
        }

        await transaction.CommitAsync(cancellationToken);
        return new GoogleLinkResult(GoogleLinkStatus.Linked);
    }
}
