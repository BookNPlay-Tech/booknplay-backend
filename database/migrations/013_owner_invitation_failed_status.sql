BEGIN;

ALTER TABLE owner_invitations
    DROP CONSTRAINT IF EXISTS chk_owner_invitations_status;

ALTER TABLE owner_invitations
    ADD CONSTRAINT chk_owner_invitations_status
    CHECK (status IN ('Pending', 'Accepted', 'Expired', 'Revoked', 'Failed'));

COMMIT;
