-- File: 003_create_sports_catalog.sql
-- Module: Sports Catalog

BEGIN;

-- 1. SPORTS
CREATE TABLE sports (
                        id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                        name VARCHAR(100) NOT NULL UNIQUE,
                        description VARCHAR(500),

                        is_active BOOLEAN NOT NULL DEFAULT TRUE,
                        position INTEGER NOT NULL DEFAULT 0,

                        created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                        created_by UUID,

                        updated_at TIMESTAMPTZ,
                        updated_by UUID,

                        CONSTRAINT fk_sports_created_by
                            FOREIGN KEY (created_by)
                                REFERENCES users(id)
                                ON DELETE SET NULL,

                        CONSTRAINT fk_sports_updated_by
                            FOREIGN KEY (updated_by)
                                REFERENCES users(id)
                                ON DELETE SET NULL,

                        CONSTRAINT ck_sports_position
                            CHECK (position >= 0)
);

CREATE INDEX idx_sports_active_position
    ON sports (is_active, position);


-- 2. SPORT FORMATS
CREATE TABLE sport_formats (
                               id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                               sport_id BIGINT NOT NULL,
                               name VARCHAR(100) NOT NULL,

                               players_per_side INTEGER NOT NULL,
                               minimum_starters INTEGER NOT NULL,
                               maximum_substitutes INTEGER NOT NULL DEFAULT 0,

                               duration_minutes INTEGER,

                               is_active BOOLEAN NOT NULL DEFAULT TRUE,

                               created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                               created_by UUID,

                               updated_at TIMESTAMPTZ,
                               updated_by UUID,

                               CONSTRAINT fk_sport_formats_sport
                                   FOREIGN KEY (sport_id)
                                       REFERENCES sports(id)
                                       ON DELETE RESTRICT,

                               CONSTRAINT fk_sport_formats_created_by
                                   FOREIGN KEY (created_by)
                                       REFERENCES users(id)
                                       ON DELETE SET NULL,

                               CONSTRAINT fk_sport_formats_updated_by
                                   FOREIGN KEY (updated_by)
                                       REFERENCES users(id)
                                       ON DELETE SET NULL,

                               CONSTRAINT uq_sport_formats_sport_name
                                   UNIQUE (sport_id, name),

                               CONSTRAINT ck_sport_formats_players
                                   CHECK (
                                       players_per_side > 0
                                           AND minimum_starters > 0
                                           AND minimum_starters <= players_per_side
                                       ),

                               CONSTRAINT ck_sport_formats_substitutes
                                   CHECK (maximum_substitutes >= 0),

                               CONSTRAINT ck_sport_formats_duration
                                   CHECK (
                                       duration_minutes IS NULL
                                           OR duration_minutes > 0
                                       )
);

CREATE INDEX idx_sport_formats_sport_active
    ON sport_formats (sport_id, is_active);


-- END OF SPORTS CATALOG MODULE

COMMIT;
