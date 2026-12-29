BEGIN;

-- Preflight: abort instead of silently merging conflicting identities.
DO $$
BEGIN
    IF EXISTS (
        SELECT 1
        FROM external_logins
        WHERE lower(provider) = 'google'
        GROUP BY provider_subject
        HAVING COUNT(*) > 1
    ) THEN
        RAISE EXCEPTION 'Migration 013 aborted: duplicate Google subject values found in external_logins.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM external_logins
        WHERE lower(provider) = 'google'
        GROUP BY user_id
        HAVING COUNT(*) > 1
    ) THEN
        RAISE EXCEPTION 'Migration 013 aborted: a user has multiple Google external logins.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM external_logins
        WHERE lower(provider) = 'google'
          AND (provider_subject IS NULL OR btrim(provider_subject) = '')
    ) THEN
        RAISE EXCEPTION 'Migration 013 aborted: blank Google subject found in external_logins.';
    END IF;

    IF EXISTS (
        SELECT 1
        FROM users
        WHERE email IS NOT NULL
        GROUP BY lower(btrim(email))
        HAVING COUNT(*) > 1
    ) THEN
        RAISE EXCEPTION 'Migration 013 aborted: conflicting user email addresses found.';
    END IF;
END
$$;

CREATE TABLE user_auth_providers (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id UUID NOT NULL,
    provider VARCHAR(20) NOT NULL,
    provider_user_id VARCHAR(255),
    password_hash TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMPTZ,

    CONSTRAINT fk_user_auth_providers_user
        FOREIGN KEY (user_id)
            REFERENCES users(id)
            ON DELETE CASCADE,

    CONSTRAINT chk_user_auth_providers_provider
        CHECK (provider IN ('Local', 'Google')),

    CONSTRAINT chk_user_auth_providers_fields
        CHECK (
            (provider = 'Local' AND provider_user_id IS NULL AND password_hash IS NOT NULL)
            OR
            (provider = 'Google' AND provider_user_id IS NOT NULL AND password_hash IS NULL)
        ),

    CONSTRAINT chk_user_auth_providers_subject_nonempty
        CHECK (provider_user_id IS NULL OR length(btrim(provider_user_id)) > 0),

    CONSTRAINT chk_user_auth_providers_password_nonempty
        CHECK (password_hash IS NULL OR length(password_hash) > 0)
);

CREATE UNIQUE INDEX uq_user_auth_providers_user_provider
    ON user_auth_providers (user_id, provider);

CREATE UNIQUE INDEX uq_user_auth_providers_provider_subject
    ON user_auth_providers (provider, provider_user_id)
    WHERE provider_user_id IS NOT NULL;

CREATE INDEX idx_user_auth_providers_user
    ON user_auth_providers (user_id);

-- Backfill existing local credentials without rehashing.
INSERT INTO user_auth_providers (user_id, provider, provider_user_id, password_hash)
SELECT id, 'Local', NULL, password_hash
FROM users
WHERE password_hash IS NOT NULL;

-- Backfill existing Google identities from the legacy table.
INSERT INTO user_auth_providers (user_id, provider, provider_user_id, password_hash)
SELECT user_id, 'Google', provider_subject, NULL
FROM external_logins
WHERE lower(provider) = 'google';

CREATE TABLE account_link_challenges (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id UUID NOT NULL,
    provider VARCHAR(20) NOT NULL,
    provider_user_id VARCHAR(255) NOT NULL,
    provider_email VARCHAR(256),
    challenge_hash CHAR(64) NOT NULL,
    expires_at TIMESTAMPTZ NOT NULL,
    consumed_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_account_link_challenges_user
        FOREIGN KEY (user_id)
            REFERENCES users(id)
            ON DELETE CASCADE,

    CONSTRAINT chk_account_link_challenges_provider
        CHECK (provider IN ('Local', 'Google')),

    CONSTRAINT chk_account_link_challenges_subject_nonempty
        CHECK (length(btrim(provider_user_id)) > 0),

    CONSTRAINT chk_account_link_challenges_hash
        CHECK (length(challenge_hash) = 64),

    CONSTRAINT chk_account_link_challenges_expiry
        CHECK (expires_at > created_at),

    CONSTRAINT chk_account_link_challenges_consumed
        CHECK (consumed_at IS NULL OR consumed_at >= created_at)
);

CREATE UNIQUE INDEX uq_account_link_challenges_hash
    ON account_link_challenges (challenge_hash);

CREATE INDEX idx_account_link_challenges_user_expiry
    ON account_link_challenges (user_id, expires_at);

COMMIT;
