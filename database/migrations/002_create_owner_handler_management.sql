-- File: 002_create_owner_handler_management.sql
-- Module: Owner & Handler Management

BEGIN;

-- 1. TURF OWNERS
CREATE TABLE turf_owners (
                             id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                             user_id UUID NOT NULL UNIQUE,

                             business_name VARCHAR(200) NOT NULL,
                             trade_license_number VARCHAR(100),
                             contact_email VARCHAR(256),
                             contact_phone VARCHAR(20),

                             status VARCHAR(20) NOT NULL DEFAULT 'Pending',

                             submitted_at TIMESTAMPTZ,
                             reviewed_at TIMESTAMPTZ,
                             reviewed_by UUID,
                             rejection_reason VARCHAR(500),

                             created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                             updated_at TIMESTAMPTZ,

                             CONSTRAINT fk_turf_owners_user
                                 FOREIGN KEY (user_id)
                                     REFERENCES users(id)
                                     ON DELETE RESTRICT,

                             CONSTRAINT fk_turf_owners_reviewed_by
                                 FOREIGN KEY (reviewed_by)
                                     REFERENCES users(id)
                                     ON DELETE RESTRICT,

                             CONSTRAINT chk_turf_owners_status
                                 CHECK (
                                     status IN (
                                                'Pending',
                                                'Approved',
                                                'Rejected',
                                                'Suspended'
                                         )
                                     ),

                             CONSTRAINT chk_turf_owners_reviewed_at
                                 CHECK (
                                     reviewed_at IS NULL
                                         OR submitted_at IS NULL
                                         OR reviewed_at >= submitted_at
                                     )
);

CREATE INDEX idx_turf_owners_status
    ON turf_owners (status);


-- 2. HANDLER ASSIGNMENTS
CREATE TABLE handler_assignments (
                                     id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                                     arena_id BIGINT NOT NULL,
                                     handler_user_id UUID NOT NULL,

                                     status VARCHAR(20) NOT NULL DEFAULT 'Invited',

                                     invited_by UUID NOT NULL,
                                     invited_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                     accepted_at TIMESTAMPTZ,
                                     revoked_at TIMESTAMPTZ,

                                     CONSTRAINT fk_handler_assignments_handler
                                         FOREIGN KEY (handler_user_id)
                                             REFERENCES users(id)
                                             ON DELETE RESTRICT,

                                     CONSTRAINT fk_handler_assignments_invited_by
                                         FOREIGN KEY (invited_by)
                                             REFERENCES users(id)
                                             ON DELETE RESTRICT,

                                     CONSTRAINT chk_handler_assignments_status
                                         CHECK (
                                             status IN (
                                                        'Invited',
                                                        'Active',
                                                        'Suspended',
                                                        'Revoked'
                                                 )
                                             ),

                                     CONSTRAINT chk_handler_assignments_accepted_at
                                         CHECK (
                                             accepted_at IS NULL
                                                 OR accepted_at >= invited_at
                                             ),

                                     CONSTRAINT chk_handler_assignments_revoked_at
                                         CHECK (
                                             revoked_at IS NULL
                                                 OR revoked_at >= invited_at
                                             )
);

-- Only one Invited or Active assignment
-- per arena and handler.

CREATE UNIQUE INDEX uq_handler_assignments_active
    ON handler_assignments (arena_id, handler_user_id)
    WHERE status IN ('Invited', 'Active');

CREATE INDEX idx_handler_assignments_arena_status
    ON handler_assignments (arena_id, status);

CREATE INDEX idx_handler_assignments_handler
    ON handler_assignments (handler_user_id);


-- 3. HANDLER PERMISSIONS
CREATE TABLE handler_permissions (
                                     id INTEGER GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                     code VARCHAR(60) NOT NULL UNIQUE,
                                     name VARCHAR(100) NOT NULL
);

INSERT INTO handler_permissions (code, name)
VALUES
    ('WALK_IN_BOOKING', 'Walk-in Booking'),
    ('CHECK_IN', 'Check-in'),
    ('CASH_COLLECTION', 'Cash Collection'),
    ('BLOCK_SLOT', 'Block Slot')
    ON CONFLICT (code) DO NOTHING;


-- 4. HANDLER ASSIGNMENT PERMISSIONS
CREATE TABLE handler_assignment_permissions (
                                                handler_assignment_id BIGINT NOT NULL,
                                                permission_id INTEGER NOT NULL,
                                                granted_by UUID NOT NULL,
                                                granted_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

                                                CONSTRAINT pk_handler_assignment_permissions
                                                    PRIMARY KEY (handler_assignment_id, permission_id),

                                                CONSTRAINT fk_handler_assignment_permissions_assignment
                                                    FOREIGN KEY (handler_assignment_id)
                                                        REFERENCES handler_assignments(id)
                                                        ON DELETE CASCADE,

                                                CONSTRAINT fk_handler_assignment_permissions_permission
                                                    FOREIGN KEY (permission_id)
                                                        REFERENCES handler_permissions(id)
                                                        ON DELETE RESTRICT,

                                                CONSTRAINT fk_handler_assignment_permissions_granted_by
                                                    FOREIGN KEY (granted_by)
                                                        REFERENCES users(id)
                                                        ON DELETE RESTRICT
);

CREATE INDEX idx_handler_assignment_permissions_permission
    ON handler_assignment_permissions (permission_id);


-- END OF OWNER & HANDLER MANAGEMENT MODULE

COMMIT;
