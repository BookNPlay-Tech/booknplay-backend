-- 005_create_bookings_inventory_allocation.sql
-- Module: Bookings & Inventory Allocation

BEGIN;


-- 1. BOOKING SOURCE
CREATE TYPE booking_source AS ENUM (
    'Online',
    'WalkIn',
    'Phone',
    'Admin'
);

-- 2. BOOKING PAYMENT OPTION
CREATE TYPE booking_payment_option AS ENUM (
    'FullPayment',
    'AdvancePayment',
    'PayAtVenue'
);

-- 3. BOOKING STATUS
CREATE TYPE booking_status AS ENUM (
    'Pending',
    'Confirmed',
    'Cancelled',
    'Completed',
    'NoShow',
    'Expired'
);

-- 4. ALLOCATION STATUS
CREATE TYPE allocation_status AS ENUM (
    'Held',
    'Active',
    'Released',
    'Expired'
);


-- 1. BOOKINGS

CREATE TABLE bookings (
                          id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                          booking_reference VARCHAR(30) NOT NULL UNIQUE,

                          court_id BIGINT NOT NULL,
                          sport_format_id BIGINT NOT NULL,
                          booked_by_id UUID NOT NULL,

                          source booking_source NOT NULL DEFAULT 'Online',
                          payment_option booking_payment_option NOT NULL,

                          start_at TIMESTAMPTZ NOT NULL,
                          end_at TIMESTAMPTZ NOT NULL,

                          amount_total NUMERIC(12,2) NOT NULL,
                          amount_advance_required NUMERIC(12,2) NOT NULL DEFAULT 0,

                          currency_code CHAR(3) NOT NULL DEFAULT 'AED',

                          status booking_status NOT NULL,

                          confirmed_at TIMESTAMPTZ,
                          cancelled_at TIMESTAMPTZ,
                          completed_at TIMESTAMPTZ,
                          no_show_marked_at TIMESTAMPTZ,

                          created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                          created_by UUID,

                          updated_at TIMESTAMPTZ,
                          updated_by UUID,

                          row_version BIGINT NOT NULL DEFAULT 1,

                          CONSTRAINT fk_bookings_court
                              FOREIGN KEY (court_id)
                                  REFERENCES courts(id)
                                  ON DELETE RESTRICT,

                          CONSTRAINT fk_bookings_sport_format
                              FOREIGN KEY (sport_format_id)
                                  REFERENCES sport_formats(id)
                                  ON DELETE RESTRICT,

                          CONSTRAINT fk_bookings_booked_by
                              FOREIGN KEY (booked_by_id)
                                  REFERENCES users(id)
                                  ON DELETE RESTRICT,

                          CONSTRAINT fk_bookings_created_by
                              FOREIGN KEY (created_by)
                                  REFERENCES users(id)
                                  ON DELETE SET NULL,

                          CONSTRAINT fk_bookings_updated_by
                              FOREIGN KEY (updated_by)
                                  REFERENCES users(id)
                                  ON DELETE SET NULL,

                          CONSTRAINT uq_bookings_id_court
                              UNIQUE (id, court_id),

                          CONSTRAINT chk_bookings_time
                              CHECK (end_at > start_at),

                          CONSTRAINT chk_bookings_amount_total
                              CHECK (amount_total >= 0),

                          CONSTRAINT chk_bookings_advance_amount
                              CHECK (
                                  amount_advance_required >= 0
                                      AND amount_advance_required <= amount_total
                                  ),

                          CONSTRAINT chk_bookings_row_version
                              CHECK (row_version > 0)
);

CREATE INDEX idx_bookings_court_schedule
    ON bookings (court_id, start_at, end_at);

CREATE INDEX idx_bookings_user_schedule
    ON bookings (booked_by_id, start_at, status);

CREATE INDEX idx_bookings_status
    ON bookings (status, start_at);


-- 2. BOOKING HOLDS

CREATE TABLE booking_holds (
                               id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                               booking_id BIGINT NOT NULL UNIQUE,

                               hold_token_hash VARCHAR(500) NOT NULL UNIQUE,

                               expires_at TIMESTAMPTZ NOT NULL,
                               released_at TIMESTAMPTZ,

                               created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                               CONSTRAINT fk_booking_holds_booking
                                   FOREIGN KEY (booking_id)
                                       REFERENCES bookings(id)
                                       ON DELETE RESTRICT,

                               CONSTRAINT chk_booking_holds_expiry
                                   CHECK (expires_at > created_at),

                               CONSTRAINT chk_booking_holds_release
                                   CHECK (
                                       released_at IS NULL
                                           OR released_at >= created_at
                                       )
);

CREATE INDEX idx_booking_holds_expiry
    ON booking_holds (expires_at)
    WHERE released_at IS NULL;


-- 3. BOOKING SLOTS

CREATE TABLE booking_slots (
                               id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                               booking_id BIGINT NOT NULL,
                               court_id BIGINT NOT NULL,

                               slot_start_at TIMESTAMPTZ NOT NULL,
                               slot_end_at TIMESTAMPTZ NOT NULL,

                               allocation_status allocation_status NOT NULL,

                               created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                               released_at TIMESTAMPTZ,

                               CONSTRAINT fk_booking_slots_booking_court
                                   FOREIGN KEY (booking_id, court_id)
                                       REFERENCES bookings(id, court_id)
                                       ON DELETE RESTRICT,

                               CONSTRAINT uq_booking_slots_booking_start
                                   UNIQUE (booking_id, slot_start_at),

                               CONSTRAINT chk_booking_slots_time
                                   CHECK (slot_end_at > slot_start_at),

                               CONSTRAINT chk_booking_slots_release
                                   CHECK (
                                       released_at IS NULL
                                           OR released_at >= created_at
                                       )
);

CREATE INDEX idx_booking_slots_court_schedule
    ON booking_slots (
                      court_id,
                      slot_start_at,
                      allocation_status
        );

CREATE INDEX idx_booking_slots_booking
    ON booking_slots (booking_id, slot_start_at);

-- Prevent duplicate active allocations for the same
-- canonical court slot.

CREATE UNIQUE INDEX uq_booking_slots_active_court_start
    ON booking_slots (court_id, slot_start_at)
    WHERE allocation_status IN ('Held', 'Active');

-- 4. BOOKING VERIFICATIONS

CREATE TABLE booking_verifications (
                                       id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                                       booking_id BIGINT NOT NULL,
                                       otp_verification_id BIGINT NOT NULL,

                                       verified_by UUID,
                                       verified_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                       CONSTRAINT fk_booking_verifications_booking
                                           FOREIGN KEY (booking_id)
                                               REFERENCES bookings(id)
                                               ON DELETE RESTRICT,

                                       CONSTRAINT fk_booking_verifications_otp
                                           FOREIGN KEY (otp_verification_id)
                                               REFERENCES otp_verifications(id)
                                               ON DELETE RESTRICT,

                                       CONSTRAINT fk_booking_verifications_verified_by
                                           FOREIGN KEY (verified_by)
                                               REFERENCES users(id)
                                               ON DELETE RESTRICT,

                                       CONSTRAINT uq_booking_verifications_booking_otp
                                           UNIQUE (booking_id, otp_verification_id)
);

CREATE INDEX idx_booking_verifications_otp
    ON booking_verifications (otp_verification_id);


-- 5. BOOKING CANCELLATIONS

CREATE TABLE booking_cancellations (
                                       id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                                       booking_id BIGINT NOT NULL,
                                       requested_by UUID NOT NULL,

                                       reason VARCHAR(500) NOT NULL,

                                       is_owner_emergency BOOLEAN NOT NULL DEFAULT FALSE,

                                       requested_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                       processed_at TIMESTAMPTZ,

                                       CONSTRAINT fk_booking_cancellations_booking
                                           FOREIGN KEY (booking_id)
                                               REFERENCES bookings(id)
                                               ON DELETE RESTRICT,

                                       CONSTRAINT fk_booking_cancellations_requested_by
                                           FOREIGN KEY (requested_by)
                                               REFERENCES users(id)
                                               ON DELETE RESTRICT,

                                       CONSTRAINT chk_booking_cancellations_reason
                                           CHECK (LENGTH(TRIM(reason)) > 0),

                                       CONSTRAINT chk_booking_cancellations_processed
                                           CHECK (
                                               processed_at IS NULL
                                                   OR processed_at >= requested_at
                                               )
);

CREATE INDEX idx_booking_cancellations_booking
    ON booking_cancellations (booking_id, requested_at DESC);

CREATE INDEX idx_booking_cancellations_requested_by
    ON booking_cancellations (requested_by, requested_at DESC);


-- 6. BOOKING CHECK-INS

CREATE TABLE booking_check_ins (
                                   id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                                   booking_id BIGINT NOT NULL UNIQUE,
                                   checked_in_by UUID NOT NULL,

                                   check_in_method VARCHAR(20) NOT NULL,

                                   checked_in_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                   CONSTRAINT fk_booking_check_ins_booking
                                       FOREIGN KEY (booking_id)
                                           REFERENCES bookings(id)
                                           ON DELETE RESTRICT,

                                   CONSTRAINT fk_booking_check_ins_checked_in_by
                                       FOREIGN KEY (checked_in_by)
                                           REFERENCES users(id)
                                           ON DELETE RESTRICT,

                                   CONSTRAINT chk_booking_check_ins_method
                                       CHECK (
                                           check_in_method IN (
                                                               'QR',
                                                               'BookingReference',
                                                               'Handler'
                                               )
                                           )
);

CREATE INDEX idx_booking_check_ins_checked_in_by
    ON booking_check_ins (checked_in_by, checked_in_at DESC);

-- 7. BOOKING STATUS HISTORY

CREATE TABLE booking_status_history (
                                        id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                                        booking_id BIGINT NOT NULL,

                                        previous_status booking_status,
                                        new_status booking_status NOT NULL,

                                        changed_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    -- Nullable for system-generated status changes.
                                        changed_by UUID,

                                        reason VARCHAR(500),

                                        CONSTRAINT fk_booking_status_history_booking
                                            FOREIGN KEY (booking_id)
                                                REFERENCES bookings(id)
                                                ON DELETE RESTRICT,

                                        CONSTRAINT fk_booking_status_history_changed_by
                                            FOREIGN KEY (changed_by)
                                                REFERENCES users(id)
                                                ON DELETE RESTRICT
);

CREATE INDEX idx_booking_status_history_booking
    ON booking_status_history (booking_id, changed_at DESC);

CREATE INDEX idx_booking_status_history_changed_by
    ON booking_status_history (changed_by, changed_at DESC);


-- END OF BOOKINGS & INVENTORY ALLOCATION MODULE

COMMIT;
