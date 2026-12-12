-- 004_create_arenas_facilities_courts.sql
-- Module: Arenas, Facilities & Courts

BEGIN;


-- 1. ARENAS
CREATE TABLE arenas (
                        id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                        owner_id BIGINT NOT NULL,
                        name VARCHAR(200) NOT NULL,
                        description VARCHAR(1500),
                        phone_number VARCHAR(20),
                        email VARCHAR(256),

                        address_line1 VARCHAR(250) NOT NULL,
                        address_line2 VARCHAR(250),
                        area VARCHAR(100),
                        city VARCHAR(100) NOT NULL,
                        emirate VARCHAR(100),
                        country_code CHAR(2) NOT NULL DEFAULT 'AE',
                        postal_code VARCHAR(20),

                        latitude NUMERIC(10,7),
                        longitude NUMERIC(10,7),
                        timezone_id VARCHAR(100) NOT NULL DEFAULT 'Asia/Dubai',

                        approval_status VARCHAR(20) NOT NULL DEFAULT 'Pending',
                        approved_at TIMESTAMPTZ,
                        approved_by UUID,
                        rejected_at TIMESTAMPTZ,
                        rejected_by UUID,
                        rejection_reason VARCHAR(500),

                        is_active BOOLEAN NOT NULL DEFAULT TRUE,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                        updated_at TIMESTAMPTZ,
                        deleted_at TIMESTAMPTZ,

                        CONSTRAINT fk_arenas_owner
                            FOREIGN KEY (owner_id)
                                REFERENCES turf_owners (id)
                                ON DELETE RESTRICT,

                        CONSTRAINT fk_arenas_approved_by
                            FOREIGN KEY (approved_by)
                                REFERENCES users (id)
                                ON DELETE SET NULL,

                        CONSTRAINT fk_arenas_rejected_by
                            FOREIGN KEY (rejected_by)
                                REFERENCES users (id)
                                ON DELETE SET NULL,

                        CONSTRAINT ck_arenas_approval_status
                            CHECK (
                                approval_status IN ('Pending', 'Approved', 'Rejected')
                                ),

                        CONSTRAINT ck_arenas_latitude
                            CHECK (latitude IS NULL OR latitude BETWEEN -90 AND 90),

                        CONSTRAINT ck_arenas_longitude
                            CHECK (longitude IS NULL OR longitude BETWEEN -180 AND 180),

                        CONSTRAINT ck_arenas_approval_timestamps
                            CHECK (
                                approved_at IS NULL OR rejected_at IS NULL
                                )
);

CREATE INDEX idx_arenas_owner_name
    ON arenas (owner_id, name);

CREATE INDEX idx_arenas_approval_status
    ON arenas (approval_status);

CREATE INDEX idx_arenas_city_active
    ON arenas (city, is_active)
    WHERE deleted_at IS NULL;


-- 2. ARENA IMAGES
CREATE TABLE arena_images (
                              id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                              arena_id BIGINT NOT NULL,
                              storage_path VARCHAR(500) NOT NULL,
                              display_order INTEGER NOT NULL DEFAULT 0,
                              is_cover BOOLEAN NOT NULL DEFAULT FALSE,
                              uploaded_by UUID,
                              uploaded_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                              deleted_at TIMESTAMPTZ,

                              CONSTRAINT fk_arena_images_arena
                                  FOREIGN KEY (arena_id)
                                      REFERENCES arenas (id)
                                      ON DELETE CASCADE,

                              CONSTRAINT fk_arena_images_uploaded_by
                                  FOREIGN KEY (uploaded_by)
                                      REFERENCES users (id)
                                      ON DELETE SET NULL,

                              CONSTRAINT ck_arena_images_display_order
                                  CHECK (display_order >= 0)
);

CREATE INDEX idx_arena_images_arena_order
    ON arena_images (arena_id, display_order)
    WHERE deleted_at IS NULL;

CREATE UNIQUE INDEX uq_arena_images_active_cover
    ON arena_images (arena_id)
    WHERE is_cover = TRUE AND deleted_at IS NULL;


-- 3. ARENA APPROVAL HISTORY
CREATE TABLE arena_approval_history (
                                        id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                        arena_id BIGINT NOT NULL,
                                        previous_status VARCHAR(20),
                                        new_status VARCHAR(20) NOT NULL,
                                        changed_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                        changed_by UUID,
                                        reason VARCHAR(500),

                                        CONSTRAINT fk_arena_approval_history_arena
                                            FOREIGN KEY (arena_id)
                                                REFERENCES arenas (id)
                                                ON DELETE RESTRICT,

                                        CONSTRAINT fk_arena_approval_history_changed_by
                                            FOREIGN KEY (changed_by)
                                                REFERENCES users (id)
                                                ON DELETE SET NULL,

                                        CONSTRAINT ck_arena_approval_history_previous
                                            CHECK (
                                                previous_status IS NULL
                                                    OR previous_status IN ('Pending', 'Approved', 'Rejected')
                                                ),

                                        CONSTRAINT ck_arena_approval_history_new
                                            CHECK (
                                                new_status IN ('Pending', 'Approved', 'Rejected')
                                                )
);

CREATE INDEX idx_arena_approval_history_arena
    ON arena_approval_history (arena_id, changed_at DESC);


-- 4. ARENA SETTINGS
CREATE TABLE arena_settings (
                                arena_id BIGINT PRIMARY KEY,
                                default_currency CHAR(3) NOT NULL DEFAULT 'AED',
                                default_slot_duration_minutes INTEGER NOT NULL DEFAULT 60,
                                default_hold_minutes INTEGER NOT NULL DEFAULT 10,
                                cancellation_cutoff_hours INTEGER NOT NULL DEFAULT 5,

                                allow_cash BOOLEAN NOT NULL DEFAULT FALSE,
                                allow_full_online BOOLEAN NOT NULL DEFAULT TRUE,
                                allow_advance_cash_balance BOOLEAN NOT NULL DEFAULT FALSE,

                                minimum_advance_amount NUMERIC(12,2),
                                minimum_advance_percent NUMERIC(5,2),

                                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                updated_at TIMESTAMPTZ,

                                CONSTRAINT fk_arena_settings_arena
                                    FOREIGN KEY (arena_id)
                                        REFERENCES arenas (id)
                                        ON DELETE CASCADE,

                                CONSTRAINT ck_arena_settings_slot_duration
                                    CHECK (default_slot_duration_minutes > 0),

                                CONSTRAINT ck_arena_settings_hold_minutes
                                    CHECK (default_hold_minutes > 0),

                                CONSTRAINT ck_arena_settings_cancellation_cutoff
                                    CHECK (cancellation_cutoff_hours >= 0),

                                CONSTRAINT ck_arena_settings_advance_amount
                                    CHECK (
                                        minimum_advance_amount IS NULL
                                            OR minimum_advance_amount >= 0
                                        ),

                                CONSTRAINT ck_arena_settings_advance_percent
                                    CHECK (
                                        minimum_advance_percent IS NULL
                                            OR minimum_advance_percent BETWEEN 0 AND 100
                                        )
);


-- 5. FACILITIES
CREATE TABLE facilities (
                            id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                            name VARCHAR(100) NOT NULL UNIQUE,
                            is_active BOOLEAN NOT NULL DEFAULT TRUE
);



-- 6. ARENA FACILITIES
CREATE TABLE arena_facilities (
                                  arena_id BIGINT NOT NULL,
                                  facility_id BIGINT NOT NULL,
                                  description VARCHAR(250),

                                  CONSTRAINT pk_arena_facilities
                                      PRIMARY KEY (arena_id, facility_id),

                                  CONSTRAINT fk_arena_facilities_arena
                                      FOREIGN KEY (arena_id)
                                          REFERENCES arenas (id)
                                          ON DELETE CASCADE,

                                  CONSTRAINT fk_arena_facilities_facility
                                      FOREIGN KEY (facility_id)
                                          REFERENCES facilities (id)
                                          ON DELETE RESTRICT
);

CREATE INDEX idx_arena_facilities_facility
    ON arena_facilities (facility_id);


-- 7. COURTS
CREATE TABLE courts (
                        id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                        arena_id BIGINT NOT NULL,
                        name VARCHAR(150) NOT NULL,
                        description VARCHAR(500),
                        court_type VARCHAR(80),
                        slot_duration_minutes INTEGER NOT NULL DEFAULT 60,
                        is_active BOOLEAN NOT NULL DEFAULT TRUE,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                        updated_at TIMESTAMPTZ,
                        deleted_at TIMESTAMPTZ,

                        CONSTRAINT fk_courts_arena
                            FOREIGN KEY (arena_id)
                                REFERENCES arenas (id)
                                ON DELETE RESTRICT,

                        CONSTRAINT uq_courts_id_arena
                            UNIQUE (id, arena_id),

    

                        CONSTRAINT ck_courts_slot_duration
                            CHECK (slot_duration_minutes > 0)
);

CREATE INDEX idx_courts_arena_active
    ON courts (arena_id, is_active)
    WHERE deleted_at IS NULL;


-- 8. COURT SPORT FORMATS
CREATE TABLE court_sport_formats (
                                     court_id BIGINT NOT NULL,
                                     sport_format_id BIGINT NOT NULL,
                                     created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                     CONSTRAINT pk_court_sport_formats
                                         PRIMARY KEY (court_id, sport_format_id),

                                     CONSTRAINT fk_court_sport_formats_court
                                         FOREIGN KEY (court_id)
                                             REFERENCES courts (id)
                                             ON DELETE CASCADE,

                                     CONSTRAINT fk_court_sport_formats_sport_format
                                         FOREIGN KEY (sport_format_id)
                                             REFERENCES sport_formats (id)
                                             ON DELETE RESTRICT
);

CREATE INDEX idx_court_sport_formats_sport_format
    ON court_sport_formats (sport_format_id);


-- 9. COURT OPERATING HOURS
CREATE TABLE court_operating_hours (
                                       id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                       court_id BIGINT NOT NULL,
                                       day_of_week SMALLINT NOT NULL,
                                       open_time TIME NOT NULL,
                                       close_time TIME NOT NULL,
                                       is_closed BOOLEAN NOT NULL DEFAULT FALSE,

                                       CONSTRAINT fk_court_operating_hours_court
                                           FOREIGN KEY (court_id)
                                               REFERENCES courts (id)
                                               ON DELETE CASCADE,

                                       CONSTRAINT ck_court_operating_hours_day
                                           CHECK (day_of_week BETWEEN 1 AND 7),

                                       CONSTRAINT ck_court_operating_hours_time
                                           CHECK (
                                               (
                                                   is_closed = TRUE
                                                       AND open_time = TIME '00:00'
                                                       AND close_time = TIME '00:00'
                                                   )
                                                   OR
                                               (
                                                   is_closed = FALSE
                                                       AND close_time > open_time
                                                   )
                                               )
);

CREATE INDEX idx_court_operating_hours_court_day
    ON court_operating_hours (court_id, day_of_week, open_time);


-- 10. COURT PRICING
CREATE TABLE court_pricing (
                               id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                               court_id BIGINT NOT NULL,
                               sport_format_id BIGINT,
                               day_of_week SMALLINT,
                               start_time TIME,
                               end_time TIME,
                               valid_from DATE,
                               valid_to DATE,
                               price_per_slot NUMERIC(12,2) NOT NULL,
                               currency_code CHAR(3) NOT NULL DEFAULT 'AED',
                               priority INTEGER NOT NULL DEFAULT 0,
                               is_active BOOLEAN NOT NULL DEFAULT TRUE,
                               created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                               CONSTRAINT fk_court_pricing_court
                                   FOREIGN KEY (court_id)
                                       REFERENCES courts (id)
                                       ON DELETE CASCADE,

                               CONSTRAINT fk_court_pricing_sport_format
                                   FOREIGN KEY (sport_format_id)
                                       REFERENCES sport_formats (id)
                                       ON DELETE RESTRICT,

                               CONSTRAINT ck_court_pricing_amount
                                   CHECK (price_per_slot >= 0),

                               CONSTRAINT ck_court_pricing_day
                                   CHECK (
                                       day_of_week IS NULL
                                           OR day_of_week BETWEEN 1 AND 7
                                       ),

                               CONSTRAINT ck_court_pricing_time
                                   CHECK (
                                       (start_time IS NULL AND end_time IS NULL)
                                           OR
                                       (
                                           start_time IS NOT NULL
                                               AND end_time IS NOT NULL
                                               AND end_time > start_time
                                           )
                                       ),

                               CONSTRAINT ck_court_pricing_validity
                                   CHECK (
                                       valid_from IS NULL
                                           OR valid_to IS NULL
                                           OR valid_to >= valid_from
                                       ),

                               CONSTRAINT ck_court_pricing_priority
                                   CHECK (priority >= 0)
);

CREATE INDEX idx_court_pricing_lookup
    ON court_pricing (
                      court_id,
                      is_active,
                      valid_from,
                      valid_to
        );


-- 11. COURT BLOCKED SLOTS
CREATE TABLE court_blocked_slots (
                                     id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                     court_id BIGINT NOT NULL,
                                     start_at TIMESTAMPTZ NOT NULL,
                                     end_at TIMESTAMPTZ NOT NULL,
                                     reason VARCHAR(500) NOT NULL,
                                     created_by UUID NOT NULL,
                                     created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                     deleted_at TIMESTAMPTZ,

                                     CONSTRAINT fk_court_blocked_slots_court
                                         FOREIGN KEY (court_id)
                                             REFERENCES courts (id)
                                             ON DELETE RESTRICT,

                                     CONSTRAINT fk_court_blocked_slots_created_by
                                         FOREIGN KEY (created_by)
                                             REFERENCES users (id)
                                             ON DELETE RESTRICT,

                                     CONSTRAINT ck_court_blocked_slots_time
                                         CHECK (end_at > start_at)
);

CREATE INDEX idx_court_blocked_slots_lookup
    ON court_blocked_slots (court_id, start_at, end_at)
    WHERE deleted_at IS NULL;


-- 12. HANDLER ASSIGNMENT ARENA FOREIGN KEY
ALTER TABLE handler_assignments
    ADD CONSTRAINT fk_handler_assignments_arena
        FOREIGN KEY (arena_id)
            REFERENCES arenas (id)
            ON DELETE RESTRICT;

COMMIT;
