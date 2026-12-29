    using BookNPlay.Application.Features.Owners.Interfaces;
    using BookNPlay.Domain.Entities.Owners;
    using BookNPlay.Infrastructure.Database;
    using Dapper;
    using System;
    using System.Collections.Generic;
    using System.Text;

    namespace BookNplay.Infrastructure.Features.Owners
    {
        public class OwnerRepository : IOwnerRepository
        {
            private readonly IDbConnectionFactory _connectionFactory;

            public OwnerRepository(IDbConnectionFactory connectionFactory)
            {
                _connectionFactory = connectionFactory;
            }

            public async Task<long> CreateAsync(TurfOwner owner)
            {
                await using var connection = await _connectionFactory.CreateConnectionAsync();

                const string sql = """
                        INSERT INTO public.turf_owners(
                        user_id,
                        business_name,
                        trade_license_number,
                        contact_email,
                        contact_phone,
                        status,
                        created_at,
                        submitted_at
                       )
                        VALUES(
                        @UserId,
                        @BusinessName,
                        @TradeLicenseNumber,
                        @ContactEmail,
                        @ContactPhone,
                        @Status,
                        @CreatedAt,
                        @SubmittedAt 
                       )
                       RETURNING id;
                       """;
                return await connection.QuerySingleAsync<long>(sql, new
                {
                    owner.UserId,
                    owner.BusinessName,
                    owner.TradeLicenseNumber,
                    owner.ContactEmail,
                    owner.ContactPhone,
                    Status = owner.Status.ToString(),
                    owner.CreatedAt,
                    owner.SubmittedAt
                });


            }

            public async Task<bool> ExistsByUserIdAsync(Guid userId)
            {
                await using var connection = await _connectionFactory.CreateConnectionAsync();
                const string sql = """
                       SELECT EXISTS(
                       SELECT 1 FROM public.turf_owners
                       WHERE user_id = @UserId
                       );
                       """;

                return await connection.QuerySingleAsync<bool>(sql, new
                {
                    UserId = userId
                });
                       

            }

            public async Task<TurfOwner?> GetByUserIdAsync(Guid userId)
            {
                await using var connection = await _connectionFactory.CreateConnectionAsync();

                const string sql = """
                                    SELECT 
                                    id AS "Id",
                                    user_id AS "UserId",
                                    business_name AS "BusinessName",
                                    trade_license_number AS "TradeLicenseNumber",
                                    contact_email AS "ContactEmail",
                                    contact_phone AS "ContactPhone",
                                    status AS "Status",
                                    submitted_at AS "SubmittedAt",
                                    reviewed_at AS "ReviewedAt",
                                    reviewed_by AS "ReviewedBy",
                                    rejection_reason AS "RejectionReason",
                                    created_at AS "CreatedAt",
                                    updated_at AS "UpdatedAt"
                                    FROM public.turf_owners
                                    WHERE user_id = @UserId;
                                    """;

                return await connection.QuerySingleOrDefaultAsync<TurfOwner>(sql, new
                {
                    UserId = userId
                }); 

            }

            public async Task<bool> UpdateAsync(TurfOwner owner)
            {
                await using var connection = await _connectionFactory.CreateConnectionAsync();

                const string sql = """
                           UPDATE public.turf_owners
                           SET 
                           business_name = @BusinessName,
                           trade_license_number = @TradeLicenseNumber,
                           contact_email = @ContactEmail,
                           contact_phone = @ContactPhone,
                           updated_at = @UpdatedAt
                           WHERE user_id = @UserId;
                           """;

                int affectedRows = await connection.ExecuteAsync(sql, new
                {
                    owner.BusinessName,
                    owner.TradeLicenseNumber,
                    owner.ContactEmail,
                    owner.ContactPhone,
                    owner.UpdatedAt,
                    owner.UserId
                });

                return affectedRows == 1;

            }
        }
    }
