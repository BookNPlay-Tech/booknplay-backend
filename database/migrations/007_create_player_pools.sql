-- 007_create_player_pools.sql
-- Module: Player Pools & Shared Contributions

BEGIN;

CREATE TYPE pool_status AS ENUM (
    'Draft',
    'Published',
    'Full',
    'Completed',
    'Cancelled',
    'Expired'
);

CREATE TYPE pool_participant_status AS ENUM (
    'Pending',
    'Confirmed',
    'Cancelled',
    'Attended',
    'NoShow'
);

CREATE TYPE contribution_status AS ENUM (
    'Pending',
    'PartiallyPaid',
    'Paid',
    'Failed',
    'Refunded'
);

-- 1. PLAYER POOLS
CREATE TABLE player_pools (
                              id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                              booking_id BIGINT NOT NULL,
                              title VARCHAR(200) NOT NULL,
                              description VARCHAR(1500),
                              capacity INTEGER NOT NULL,
                              contribution_amount NUMERIC(12,2) NOT NULL DEFAULT 0,
                              status pool_status NOT NULL DEFAULT 'Draft',
                              published_at TIMESTAMPTZ,
                              starts_at TIMESTAMPTZ NOT NULL,
                              ends_at TIMESTAMPTZ NOT NULL,
                              cancelled_at TIMESTAMPTZ,
                              cancellation_reason VARCHAR(500),
                              created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                              updated_at TIMESTAMPTZ,

                              CONSTRAINT uq_player_pools_booking
                                  UNIQUE (booking_id),

                              CONSTRAINT fk_player_pools_booking
                                  FOREIGN KEY (booking_id)
                                      REFERENCES bookings(id)
                                      ON DELETE RESTRICT,

                              CONSTRAINT ck_player_pools_capacity
                                  CHECK (capacity > 0),

                              CONSTRAINT ck_player_pools_contribution
                                  CHECK (contribution_amount >= 0),

                              CONSTRAINT ck_player_pools_time
                                  CHECK (ends_at > starts_at),

                              CONSTRAINT ck_player_pools_published_at
                                  CHECK (
                                      status = 'Draft'
                                          OR published_at IS NOT NULL
                                      ),

                              CONSTRAINT ck_player_pools_cancellation
                                  CHECK (
                                      (status = 'Cancelled' AND cancelled_at IS NOT NULL)
                                          OR
                                      (status <> 'Cancelled' AND cancelled_at IS NULL)
                                      )
);

CREATE INDEX idx_player_pools_status_start
    ON player_pools(status, starts_at);


-- 2. POOL PARTICIPANTS
CREATE TABLE pool_participants (
                                   id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                   player_pool_id BIGINT NOT NULL,
                                   user_id UUID NOT NULL,
                                   status pool_participant_status NOT NULL,
                                   joined_at TIMESTAMPTZ,
                                   cancelled_at TIMESTAMPTZ,
                                   attendance_marked_at TIMESTAMPTZ,
                                   attendance_marked_by UUID,
                                   created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                   updated_at TIMESTAMPTZ,

                                   CONSTRAINT fk_pool_participants_pool
                                       FOREIGN KEY (player_pool_id)
                                           REFERENCES player_pools(id)
                                           ON DELETE RESTRICT,

                                   CONSTRAINT fk_pool_participants_user
                                       FOREIGN KEY (user_id)
                                           REFERENCES users(id)
                                           ON DELETE RESTRICT,

                                   CONSTRAINT fk_pool_participants_attendance_marked_by
                                       FOREIGN KEY (attendance_marked_by)
                                           REFERENCES users(id)
                                           ON DELETE RESTRICT,

                                   CONSTRAINT uq_pool_participants_pool_user
                                       UNIQUE (player_pool_id, user_id),

                                   CONSTRAINT ck_pool_participants_attendance
                                       CHECK (
                                           (attendance_marked_at IS NULL AND attendance_marked_by IS NULL)
                                               OR
                                           (attendance_marked_at IS NOT NULL AND attendance_marked_by IS NOT NULL)
                                           ),

                                   CONSTRAINT ck_pool_participants_cancellation
                                       CHECK (
                                           (status = 'Cancelled' AND cancelled_at IS NOT NULL)
                                               OR
                                           (status <> 'Cancelled' AND cancelled_at IS NULL)
                                           )
);

CREATE INDEX idx_pool_participants_pool_status
    ON pool_participants(player_pool_id, status);


-- 3. POOL WAITLIST

CREATE TABLE pool_waitlist (
                               id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                               player_pool_id BIGINT NOT NULL,
                               user_id UUID NOT NULL,
                               position INTEGER NOT NULL,
                               status VARCHAR(20) NOT NULL DEFAULT 'Waiting',
                               joined_waitlist_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                               promoted_at TIMESTAMPTZ,
                               expired_at TIMESTAMPTZ,

                               CONSTRAINT fk_pool_waitlist_pool
                                   FOREIGN KEY (player_pool_id)
                                       REFERENCES player_pools(id)
                                       ON DELETE RESTRICT,

                               CONSTRAINT fk_pool_waitlist_user
                                   FOREIGN KEY (user_id)
                                       REFERENCES users(id)
                                       ON DELETE RESTRICT,

                               CONSTRAINT uq_pool_waitlist_pool_user
                                   UNIQUE (player_pool_id, user_id),

                               CONSTRAINT uq_pool_waitlist_pool_position
                                   UNIQUE (player_pool_id, position),

                               CONSTRAINT ck_pool_waitlist_position
                                   CHECK (position > 0),

                               CONSTRAINT ck_pool_waitlist_status
                                   CHECK (status IN ('Waiting', 'Promoted', 'Expired', 'Cancelled')),

                               CONSTRAINT ck_pool_waitlist_promoted
                                   CHECK (
                                       status <> 'Promoted'
                                           OR promoted_at IS NOT NULL
                                       ),

                               CONSTRAINT ck_pool_waitlist_expired
                                   CHECK (
                                       status <> 'Expired'
                                           OR expired_at IS NOT NULL
                                       )
);

CREATE INDEX idx_pool_waitlist_pool_status
    ON pool_waitlist(player_pool_id, status);


-- 4. PARTICIPANT RESERVATIONS

CREATE TABLE participant_reservations (
                                          id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                          player_pool_id BIGINT NOT NULL,
                                          user_id UUID NOT NULL,
                                          hold_token_hash VARCHAR(500) NOT NULL,
                                          expires_at TIMESTAMPTZ NOT NULL,
                                          consumed_at TIMESTAMPTZ,
                                          released_at TIMESTAMPTZ,
                                          created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                          CONSTRAINT fk_participant_reservations_pool
                                              FOREIGN KEY (player_pool_id)
                                                  REFERENCES player_pools(id)
                                                  ON DELETE RESTRICT,

                                          CONSTRAINT fk_participant_reservations_user
                                              FOREIGN KEY (user_id)
                                                  REFERENCES users(id)
                                                  ON DELETE RESTRICT,

                                          CONSTRAINT uq_participant_reservations_token
                                              UNIQUE (hold_token_hash),

                                          CONSTRAINT ck_participant_reservations_expiry
                                              CHECK (expires_at > created_at),

                                          CONSTRAINT ck_participant_reservations_consumed
                                              CHECK (
                                                  consumed_at IS NULL
                                                      OR consumed_at >= created_at
                                                  ),

                                          CONSTRAINT ck_participant_reservations_released
                                              CHECK (
                                                  released_at IS NULL
                                                      OR released_at >= created_at
                                                  ),

                                          CONSTRAINT ck_participant_reservations_state
                                              CHECK (
                                                  NOT (
                                                      consumed_at IS NOT NULL
                                                          AND released_at IS NOT NULL
                                                      )
                                                  )
);

CREATE INDEX idx_participant_reservations_pool_user_expiry
    ON participant_reservations(
                                player_pool_id,
                                user_id,
                                expires_at
        );


-- 5. POOL CONTRIBUTIONS

CREATE TABLE pool_contributions (
                                    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                    pool_participant_id BIGINT NOT NULL,
                                    amount_due NUMERIC(12,2) NOT NULL,
                                    amount_paid NUMERIC(12,2) NOT NULL DEFAULT 0,
                                    status contribution_status NOT NULL,
                                    due_at TIMESTAMPTZ,
                                    paid_at TIMESTAMPTZ,
                                    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                    updated_at TIMESTAMPTZ,

                                    CONSTRAINT uq_pool_contributions_participant
                                        UNIQUE (pool_participant_id),

                                    CONSTRAINT fk_pool_contributions_participant
                                        FOREIGN KEY (pool_participant_id)
                                            REFERENCES pool_participants(id)
                                            ON DELETE RESTRICT,

                                    CONSTRAINT ck_pool_contributions_amount_due
                                        CHECK (amount_due >= 0),

                                    CONSTRAINT ck_pool_contributions_amount_paid
                                        CHECK (
                                            amount_paid >= 0
                                                AND amount_paid <= amount_due
                                            ),

                                    CONSTRAINT ck_pool_contributions_paid_at
                                        CHECK (
                                            status <> 'Paid'
                                                OR paid_at IS NOT NULL
                                            )
);

CREATE INDEX idx_pool_contributions_status
    ON pool_contributions(status);


-- 6. PAYMENT TRANSACTION POOL CONTRIBUTION FOREIGN KEY

ALTER TABLE payment_transactions
    ADD CONSTRAINT fk_payment_transactions_pool_contribution
        FOREIGN KEY (pool_contribution_id)
            REFERENCES pool_contributions(id)
            ON DELETE RESTRICT;

CREATE INDEX idx_payment_transactions_pool_contribution
    ON payment_transactions(pool_contribution_id)
    WHERE pool_contribution_id IS NOT NULL;


COMMIT;
