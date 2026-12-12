
-- File: 001_create_identity_access.sql
-- Module: Identity & Access
-- Role Strategy: Single role per account

BEGIN;

-- 1. ROLES
CREATE TABLE roles (
                       id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                       code VARCHAR(40) NOT NULL UNIQUE,
                       name VARCHAR(80) NOT NULL UNIQUE
);

INSERT INTO roles (code, name)
VALUES
    ('PLAYER', 'Player'),
    ('TURF_OWNER', 'Turf Owner'),
    ('TURF_HANDLER', 'Turf Handler'),
    ('SUPER_ADMIN', 'Super Admin')
    ON CONFLICT (code) DO NOTHING;


-- 2. USERS
CREATE TABLE users (
                       id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
                       role_id INTEGER NOT NULL,
                       full_name VARCHAR(150) NOT NULL,
                       user_name VARCHAR(100),
                       normalized_user_name VARCHAR(100),
                       email VARCHAR(256),
                       normalized_email VARCHAR(256),
                       phone_number VARCHAR(20),
                       phone_verified_at TIMESTAMPTZ,
                       profile_image_path VARCHAR(500),
                       city VARCHAR(100),
                       country_code CHAR(2) NOT NULL DEFAULT 'AE',
                       account_status VARCHAR(20) NOT NULL DEFAULT 'Active',
                       last_login_at TIMESTAMPTZ,
                       created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                       updated_at TIMESTAMPTZ,
                       deleted_at TIMESTAMPTZ,
                       deleted_by UUID,

                       CONSTRAINT fk_users_role
                           FOREIGN KEY (role_id)
                               REFERENCES roles(id)
                               ON DELETE RESTRICT,

                       CONSTRAINT fk_users_deleted_by
                           FOREIGN KEY (deleted_by)
                               REFERENCES users(id)
                               ON DELETE RESTRICT,

                       CONSTRAINT chk_users_account_status
                           CHECK (
                               account_status IN (
                                                  'Active',
                                                  'Suspended',
                                                  'Deactivated'
                                   )
                               )
);

-- Indexes
CREATE UNIQUE INDEX uq_users_normalized_user_name
    ON users (normalized_user_name)
    WHERE normalized_user_name IS NOT NULL;

CREATE UNIQUE INDEX uq_users_normalized_email
    ON users (normalized_email)
    WHERE normalized_email IS NOT NULL;

CREATE UNIQUE INDEX uq_users_phone_number
    ON users (phone_number)
    WHERE phone_number IS NOT NULL;

CREATE INDEX idx_users_role
    ON users (role_id);

CREATE INDEX idx_users_account_status
    ON users (account_status);


-- 3. USER PROFILES
CREATE TABLE user_profiles (
                               user_id UUID PRIMARY KEY,
                               date_of_birth DATE,
                               bio VARCHAR(500),
                               preferred_language VARCHAR(10),
                               preferred_city VARCHAR(100),
                               created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                               updated_at TIMESTAMPTZ,

                               CONSTRAINT fk_user_profiles_user
                                   FOREIGN KEY (user_id)
                                       REFERENCES users(id)
                                       ON DELETE CASCADE
);


-- 4. EXTERNAL LOGINS
CREATE TABLE external_logins (
                                 id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                 user_id UUID NOT NULL,
                                 provider VARCHAR(30) NOT NULL,
                                 provider_subject VARCHAR(255) NOT NULL,
                                 provider_email VARCHAR(256),
                                 created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                 CONSTRAINT fk_external_logins_user
                                     FOREIGN KEY (user_id)
                                         REFERENCES users(id)
                                         ON DELETE CASCADE,

                                 CONSTRAINT uq_external_logins_provider_subject
                                     UNIQUE (provider, provider_subject)
);

CREATE INDEX idx_external_logins_user
    ON external_logins (user_id);


-- 5. REFRESH TOKENS
CREATE TABLE refresh_tokens (
                                id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                user_id UUID NOT NULL,
                                token_hash VARCHAR(500) NOT NULL UNIQUE,
                                expires_at TIMESTAMPTZ NOT NULL,
                                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                revoked_at TIMESTAMPTZ,
                                replaced_by_token_id BIGINT,
                                reuse_detected_at TIMESTAMPTZ,
                                created_ip VARCHAR(45),

                                CONSTRAINT fk_refresh_tokens_user
                                    FOREIGN KEY (user_id)
                                        REFERENCES users(id)
                                        ON DELETE CASCADE,

                                CONSTRAINT fk_refresh_tokens_replaced_by
                                    FOREIGN KEY (replaced_by_token_id)
                                        REFERENCES refresh_tokens(id)
                                        ON DELETE RESTRICT,

                                CONSTRAINT chk_refresh_tokens_expiry
                                    CHECK (expires_at > created_at),

                                CONSTRAINT chk_refresh_tokens_revoked
                                    CHECK (
                                        revoked_at IS NULL
                                            OR revoked_at >= created_at
                                        )
);

CREATE INDEX idx_refresh_tokens_user
    ON refresh_tokens (user_id);

CREATE INDEX idx_refresh_tokens_expiry
    ON refresh_tokens (expires_at);


-- 6. OTP VERIFICATIONS
CREATE TABLE otp_verifications (
                                   id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                   user_id UUID,
                                   booking_id BIGINT,
                                   phone_number VARCHAR(20) NOT NULL,
                                   purpose VARCHAR(30) NOT NULL,
                                   otp_hash VARCHAR(500) NOT NULL,
                                   expires_at TIMESTAMPTZ NOT NULL,
                                   verified_at TIMESTAMPTZ,
                                   consumed_at TIMESTAMPTZ,
                                   attempt_count INTEGER NOT NULL DEFAULT 0,
                                   resend_available_at TIMESTAMPTZ,
                                   created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                   CONSTRAINT fk_otp_verifications_user
                                       FOREIGN KEY (user_id)
                                           REFERENCES users(id)
                                           ON DELETE SET NULL,

                                   CONSTRAINT chk_otp_verifications_purpose
                                       CHECK (
                                           purpose IN (
                                                       'PhoneVerification',
                                                       'BookingVerification',
                                                       'PhoneChange'
                                               )
                                           ),

                                   CONSTRAINT chk_otp_verifications_attempt_count
                                       CHECK (attempt_count >= 0),

                                   CONSTRAINT chk_otp_verifications_expiry
                                       CHECK (expires_at > created_at),

                                   CONSTRAINT chk_otp_verifications_verified
                                       CHECK (
                                           verified_at IS NULL
                                               OR verified_at >= created_at
                                           ),

                                   CONSTRAINT chk_otp_verifications_consumed
                                       CHECK (
                                           consumed_at IS NULL
                                               OR consumed_at >= created_at
                                           )
);

-- Indexes
CREATE INDEX idx_otp_verifications_phone_purpose
    ON otp_verifications (phone_number, purpose, expires_at);

CREATE INDEX idx_otp_verifications_user_purpose
    ON otp_verifications (user_id, purpose, created_at);

CREATE INDEX idx_otp_verifications_booking
    ON otp_verifications (booking_id);


-- END OF IDENTITY & ACCESS MODULE

COMMIT;
