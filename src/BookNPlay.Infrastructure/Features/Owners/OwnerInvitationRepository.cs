using BookNPlay.Application.Features.Owners.Interfaces;
using BookNPlay.Domain.Entities.Owners;
using BookNPlay.Domain.Enums.Owners;
using BookNPlay.Infrastructure.Database;
using Dapper;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookNplay.Infrastructure.Features.Owners
{
    public class OwnerInvitationRepository : IOwnerInvitationRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public OwnerInvitationRepository(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        public async Task<long> CreateAsync(OwnerInvitation invitation)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync();

            const string sql = """
                INSERT INTO public.owner_invitations
                (
                    email,
                    normalized_email,
                    business_name,
                    token_hash,
                    status,
                    invited_by,
                    invited_at,
                    expires_at
                )
                VALUES
                (
                    @Email,
                    @NormalizedEmail,
                    @BusinessName,
                    @TokenHash,
                    @Status,
                    @InvitedBy,
                    @InvitedAt,
                    @ExpiresAt
                )
                RETURNING id;
                """;

            return await connection.QuerySingleAsync<long>(sql, new
            {
                invitation.Email,
                invitation.NormalizedEmail,
                invitation.BusinessName,
                invitation.TokenHash,
                Status = invitation.Status.ToString(),
                invitation.InvitedBy,
                invitation.InvitedAt,
                invitation.ExpiresAt
            });
        }

        public async Task ExpireAsync(long invitationId)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync();

            const string sql = """
                UPDATE public.owner_invitations
                SET status = @Status
                WHERE id = @Id AND status = @Pending;
                """;

            await connection.ExecuteAsync(sql, new
            {
                Id = invitationId,
                Status = OwnerInvitationStatus.Expired.ToString(),
                Pending = OwnerInvitationStatus.Pending.ToString()
            });
        }

        public async Task MarkFailedAsync(long invitationId)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync();

            const string sql = """
                UPDATE public.owner_invitations
                SET status = @Status
                WHERE id = @Id AND status = @Pending;
                """;

            await connection.ExecuteAsync(sql, new
            {
                Id = invitationId,
                Status = OwnerInvitationStatus.Failed.ToString(),
                Pending = OwnerInvitationStatus.Pending.ToString()
            });
        }

        public async Task<OwnerInvitation?> GetByTokenHashAsync(string tokenHash)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync();

            const string sql = """
                SELECT
                    id AS "Id",
                    email AS "Email",
                    normalized_email AS "NormalizedEmail",
                    business_name AS "BusinessName",
                    token_hash AS "TokenHash",
                    status AS "Status",
                    invited_by AS "InvitedBy",
                    invited_at AS "InvitedAt",
                    expires_at AS "ExpiresAt",
                    accepted_at AS "AcceptedAt",
                    accepted_by_user_id AS "AcceptedByUserId",
                    turf_owner_id AS "TurfOwnerId"
                FROM public.owner_invitations
                WHERE token_hash = @TokenHash
                LIMIT 1;
                """;

            return await connection.QuerySingleOrDefaultAsync<OwnerInvitation>(sql, new { TokenHash = tokenHash });
        }

        public async Task<OwnerInvitation?> GetPendingByNormalizedEmailAsync(string normalizedEmail)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync();

            const string sql = """
                SELECT
                    id AS "Id",
                    email AS "Email",
                    normalized_email AS "NormalizedEmail",
                    business_name AS "BusinessName",
                    token_hash AS "TokenHash",
                    status AS "Status",
                    invited_by AS "InvitedBy",
                    invited_at AS "InvitedAt",
                    expires_at AS "ExpiresAt",
                    accepted_at AS "AcceptedAt",
                    accepted_by_user_id AS "AcceptedByUserId",
                    turf_owner_id AS "TurfOwnerId"
                FROM public.owner_invitations
                WHERE normalized_email = @NormalizedEmail
                  AND status = @Status
                ORDER BY invited_at DESC
                LIMIT 1;
                """;

            return await connection.QuerySingleOrDefaultAsync<OwnerInvitation>(sql, new
            {
                NormalizedEmail = normalizedEmail,
                Status = OwnerInvitationStatus.Pending.ToString()
            });
        }

        public async Task<bool> IsEmailRegisteredAsOwnerAsync(string normalizedEmail)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync();

            const string sql = """
                SELECT EXISTS(
                    SELECT 1
                    FROM public.turf_owners o
                    JOIN public.users u ON u.id = o.user_id
                    WHERE UPPER(u.email) = @Email
                );
                """;

            return await connection.QuerySingleAsync<bool>(sql, new { Email = normalizedEmail });
        }

        public async Task<long> AcceptAsync(OwnerInvitation invitation, Guid userId, string businessName,
            string? tradeLicenseNumber, string? contactEmail, string? contactPhone)
        {
            await using var connection = await _connectionFactory.CreateConnectionAsync();
            await using var transaction = await connection.BeginTransactionAsync();

            var existingOwner = await connection.QuerySingleAsync<bool>(new CommandDefinition(
                "SELECT EXISTS(SELECT 1 FROM public.turf_owners WHERE user_id = @UserId);",
                new { UserId = userId },
                transaction));

            if (existingOwner)
            {
                throw new InvalidOperationException("User is already registered as a Turf Owner.");
            }

            var ownerId = await connection.QuerySingleAsync<long>(new CommandDefinition("""
                INSERT INTO public.turf_owners
                (
                    user_id,
                    business_name,
                    trade_license_number,
                    contact_email,
                    contact_phone,
                    status,
                    created_at,
                    submitted_at
                )
                VALUES
                (
                    @UserId,
                    @BusinessName,
                    @TradeLicenseNumber,
                    @ContactEmail,
                    @ContactPhone,
                    @Status,
                    NOW(),
                    NOW()
                )
                RETURNING id;
                """,
                new
                {
                    UserId = userId,
                    BusinessName = businessName,
                    TradeLicenseNumber = tradeLicenseNumber,
                    ContactEmail = contactEmail,
                    ContactPhone = contactPhone,
                    Status = TurfOwnerStatus.Pending.ToString()
                },
                transaction));

            await connection.ExecuteAsync(new CommandDefinition("""
                UPDATE public.users
                SET role_id = (SELECT id FROM public.roles WHERE code = 'TURF_OWNER'),
                    updated_at = NOW()
                WHERE id = @UserId;
                """,
                new { UserId = userId },
                transaction));

            var affected = await connection.ExecuteAsync(new CommandDefinition("""
                UPDATE public.owner_invitations
                SET status = @Status,
                    accepted_at = NOW(),
                    accepted_by_user_id = @UserId,
                    turf_owner_id = @OwnerId
                WHERE id = @Id AND status = @Pending;
                """,
                new
                {
                    Id = invitation.Id,
                    Status = OwnerInvitationStatus.Accepted.ToString(),
                    UserId = userId,
                    OwnerId = ownerId,
                    Pending = OwnerInvitationStatus.Pending.ToString()
                },
                transaction));

            if (affected != 1)
            {
                throw new InvalidOperationException("Invitation could not be accepted.");
            }

            await transaction.CommitAsync();
            return ownerId;
        }
    }
}
