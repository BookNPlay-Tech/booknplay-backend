-- File: 012_create_owner_invitations.sql
-- Module: Owner invitation flow

BEGIN;

CREATE TABLE owner_invitations (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    email VARCHAR(256) NOT NULL,
    normalized_email VARCHAR(256) NOT NULL,
    business_name VARCHAR(200),
    token_hash VARCHAR(128) NOT NULL UNIQUE,
    status VARCHAR(20) NOT NULL DEFAULT 'Pending',
    invited_by UUID NOT NULL,
    invited_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    expires_at TIMESTAMPTZ NOT NULL,
    accepted_at TIMESTAMPTZ,
    accepted_by_user_id UUID,
    turf_owner_id BIGINT,

    CONSTRAINT fk_owner_invitations_invited_by
        FOREIGN KEY (invited_by)
            REFERENCES users(id)
            ON DELETE RESTRICT,

    CONSTRAINT fk_owner_invitations_accepted_by_user
        FOREIGN KEY (accepted_by_user_id)
            REFERENCES users(id)
            ON DELETE RESTRICT,

    CONSTRAINT fk_owner_invitations_turf_owner
        FOREIGN KEY (turf_owner_id)
            REFERENCES turf_owners(id)
            ON DELETE RESTRICT,

    CONSTRAINT chk_owner_invitations_status
        CHECK (status IN ('Pending', 'Accepted', 'Expired', 'Revoked')),

    CONSTRAINT chk_owner_invitations_expiry
        CHECK (expires_at > invited_at)
);

CREATE INDEX idx_owner_invitations_normalized_email
    ON owner_invitations (normalized_email);

CREATE INDEX idx_owner_invitations_status_expiry
    ON owner_invitations (status, expires_at);

CREATE UNIQUE INDEX uq_owner_invitations_pending_email
    ON owner_invitations (normalized_email)
    WHERE status = 'Pending';

COMMIT;
