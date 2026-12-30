using BookNPlay.Application.Features.Handlers.DTOs;
using BookNPlay.Application.Features.Handlers.Interfaces;
using BookNPlay.Infrastructure.Database;
using Dapper;

namespace BookNPlay.Infrastructure.Features.Handlers;

public sealed class HandlerOperationsRepository : IHandlerOperationsRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public HandlerOperationsRepository(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<long> CreateBlockedSlotAsync(long courtId, Guid createdBy, DateTimeOffset startAt, DateTimeOffset endAt, string reason, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO court_blocked_slots (court_id, start_at, end_at, reason, created_by, created_at)
            VALUES (@CourtId, @StartAt, @EndAt, @Reason, @CreatedBy, NOW())
            RETURNING id;
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<long>(new CommandDefinition(
            sql,
            new { CourtId = courtId, StartAt = startAt, EndAt = endAt, Reason = reason, CreatedBy = createdBy },
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<BlockedSlotResponse>> GetBlockedSlotsAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT cbs.id AS Id,
                   cbs.court_id AS CourtId,
                   c.arena_id AS ArenaId,
                   cbs.start_at AS StartAt,
                   cbs.end_at AS EndAt,
                   cbs.reason AS Reason,
                   NULL::text AS BlockType,
                   cbs.created_by AS CreatedBy,
                   cbs.created_at AS CreatedAt
            FROM court_blocked_slots cbs
            INNER JOIN courts c ON c.id = cbs.court_id
            WHERE c.arena_id = @ArenaId
              AND cbs.deleted_at IS NULL
              AND cbs.start_at < @DayEnd
              AND cbs.end_at > @DayStart
            ORDER BY cbs.start_at DESC;
            """;

        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        var rows = await connection.QueryAsync<BlockedSlotResponse>(new CommandDefinition(
            sql,
            new { ArenaId = arenaId, DayStart = dayStart, DayEnd = dayEnd },
            cancellationToken: cancellationToken));

        // Extract [Type] prefix if present.
        return rows.Select(r =>
        {
            var type = r.BlockType;
            var reason = r.Reason;
            if (!string.IsNullOrWhiteSpace(reason) && reason.StartsWith('['))
            {
                var idx = reason.IndexOf(']');
                if (idx > 1)
                {
                    type = reason[1..idx];
                }
            }
            return r with { BlockType = type, Reason = reason };
        }).ToList();
    }

    public async Task<bool> CourtBelongsToArenaAsync(long arenaId, long courtId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1 FROM courts
                WHERE id = @CourtId AND arena_id = @ArenaId
            );
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(sql, new { ArenaId = arenaId, CourtId = courtId }, cancellationToken: cancellationToken));
    }

    public async Task<bool> HasBlockedOverlapAsync(long courtId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1
                FROM court_blocked_slots
                WHERE court_id = @CourtId
                  AND deleted_at IS NULL
                  AND start_at < @EndAt
                  AND end_at > @StartAt
            );
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(sql, new { CourtId = courtId, StartAt = startAt, EndAt = endAt }, cancellationToken: cancellationToken));
    }

    public async Task<int> GetTodayBookingsCountAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM bookings b
            INNER JOIN courts c ON c.id = b.court_id
            WHERE c.arena_id = @ArenaId
              AND b.start_at < @DayEnd
              AND b.end_at > @DayStart
              AND b.status IN ('Pending', 'Confirmed', 'Completed');
            """;

        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { ArenaId = arenaId, DayStart = dayStart, DayEnd = dayEnd }, cancellationToken: cancellationToken));
    }

    public async Task<int> GetBlockedSlotsCountAsync(long arenaId, DateOnly date, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM court_blocked_slots cbs
            INNER JOIN courts c ON c.id = cbs.court_id
            WHERE c.arena_id = @ArenaId
              AND cbs.deleted_at IS NULL
              AND cbs.start_at < @DayEnd
              AND cbs.end_at > @DayStart;
            """;

        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { ArenaId = arenaId, DayStart = dayStart, DayEnd = dayEnd }, cancellationToken: cancellationToken));
    }

    public async Task<int> GetActiveHandlersCountAsync(long arenaId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT COUNT(*)
            FROM handler_assignments
            WHERE arena_id = @ArenaId
              AND status = 'Active';
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { ArenaId = arenaId }, cancellationToken: cancellationToken));
    }

    public async Task<bool> HasBookingConflictAsync(long courtId, DateTimeOffset startAt, DateTimeOffset endAt, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT EXISTS (
                SELECT 1
                FROM booking_slots
                WHERE court_id = @CourtId
                  AND allocation_status IN ('Held', 'Active')
                  AND slot_start_at < @EndAt
                  AND slot_end_at > @StartAt
            );
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            sql,
            new { CourtId = courtId, StartAt = startAt, EndAt = endAt },
            cancellationToken: cancellationToken));
    }

    public async Task<OfflineBookingResponse> CreateOfflineBookingAsync(CreateOfflineBookingRequest request, string bookingReference, CancellationToken cancellationToken = default)
    {
        const string insertBookingSql = """
            INSERT INTO bookings (
                booking_reference,
                court_id,
                sport_format_id,
                booked_by_id,
                source,
                payment_option,
                start_at,
                end_at,
                amount_total,
                amount_advance_required,
                currency_code,
                status,
                confirmed_at,
                created_at,
                created_by,
                updated_at,
                updated_by,
                row_version
            )
            VALUES (
                @BookingReference,
                @CourtId,
                @SportFormatId,
                @BookedById,
                'WalkIn'::booking_source,
                'PayAtVenue'::booking_payment_option,
                @StartAt,
                @EndAt,
                @AmountTotal,
                0,
                @CurrencyCode,
                'Confirmed'::booking_status,
                NOW(),
                NOW(),
                @CreatedBy,
                NOW(),
                @CreatedBy,
                1
            )
            RETURNING id;
            """;

        const string insertSlotSql = """
            INSERT INTO booking_slots (
                booking_id,
                court_id,
                slot_start_at,
                slot_end_at,
                allocation_status,
                created_at
            )
            VALUES (
                @BookingId,
                @CourtId,
                @StartAt,
                @EndAt,
                'Active'::allocation_status,
                NOW()
            );
            """;

        const string insertWalkInSql = """
            INSERT INTO booking_walk_in_customers (
                booking_id,
                customer_name,
                customer_phone,
                notes,
                created_at
            )
            VALUES (
                @BookingId,
                @CustomerName,
                @CustomerPhone,
                @Notes,
                NOW()
            );
            """;

        await using var connection = await _connectionFactory.CreateConnectionAsync();
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var bookingId = await connection.ExecuteScalarAsync<long>(new CommandDefinition(
                insertBookingSql,
                new
                {
                    BookingReference = bookingReference,
                    request.CourtId,
                    request.SportFormatId,
                    BookedById = request.HandlerUserId,
                    request.StartAt,
                    request.EndAt,
                    request.AmountTotal,
                    request.CurrencyCode,
                    CreatedBy = request.HandlerUserId
                },
                tx,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                insertSlotSql,
                new { BookingId = bookingId, request.CourtId, request.StartAt, request.EndAt },
                tx,
                cancellationToken: cancellationToken));

            await connection.ExecuteAsync(new CommandDefinition(
                insertWalkInSql,
                new { BookingId = bookingId, request.CustomerName, request.CustomerPhone, request.Notes },
                tx,
                cancellationToken: cancellationToken));

            await tx.CommitAsync(cancellationToken);

            return new OfflineBookingResponse(
                bookingId,
                bookingReference,
                request.ArenaId,
                request.CourtId,
                request.SportFormatId,
                request.HandlerUserId,
                "WalkIn",
                "Confirmed",
                request.StartAt,
                request.EndAt,
                request.AmountTotal,
                request.CurrencyCode,
                request.CustomerName,
                request.CustomerPhone,
                request.Notes);
        }
        catch (Npgsql.PostgresException ex) when (ex.SqlState == "23505")
        {
            await tx.RollbackAsync(cancellationToken);
            throw new InvalidOperationException("Selected time overlaps with an existing booking.", ex);
        }
        catch
        {
            await tx.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
