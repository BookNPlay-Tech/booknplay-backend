BEGIN;
ALTER TABLE users ADD COLUMN password_hash text;
ALTER TABLE refresh_tokens ADD COLUMN access_hash varchar(64), ADD COLUMN family_id uuid NOT NULL DEFAULT gen_random_uuid();
CREATE UNIQUE INDEX uq_session_access ON refresh_tokens(access_hash) WHERE access_hash IS NOT NULL;
CREATE INDEX idx_refresh_family ON refresh_tokens(family_id);
COMMIT;
