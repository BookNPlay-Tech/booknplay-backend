-- File: 012_seed_sports_catalog.sql
-- Module: Sports Catalog (seed data). Tables are created in 003_create_sports_catalog.sql.
-- Idempotent: safe to re-run.

BEGIN;

INSERT INTO sports (name, description, position) VALUES
    ('Football',   'Turf football in 5, 7 and 11-a-side formats', 1),
    ('Cricket',    'Box and turf cricket',                         2),
    ('Badminton',  'Indoor badminton courts',                      3),
    ('Basketball', 'Full and half-court basketball',               4),
    ('Tennis',     'Hard and clay tennis courts',                  5),
    ('Volleyball', 'Indoor and beach volleyball',                  6)
ON CONFLICT (name) DO NOTHING;

INSERT INTO sport_formats (sport_id, name, players_per_side, minimum_starters, maximum_substitutes, duration_minutes)
SELECT s.id, v.name, v.players, v.min_starters, v.max_subs, v.duration
FROM (VALUES
    ('Football',   '5-a-side',             5,  4, 5, 60),
    ('Football',   '7-a-side',             7,  5, 5, 60),
    ('Football',   '11-a-side',           11,  7, 7, 90),
    ('Cricket',    'Box Cricket 6-a-side', 6,  5, 4, 60),
    ('Badminton',  'Singles',              1,  1, 0, 45),
    ('Badminton',  'Doubles',              2,  2, 0, 45),
    ('Basketball', '3x3',                  3,  3, 2, 30),
    ('Basketball', '5-a-side',             5,  4, 5, 60),
    ('Tennis',     'Singles',              1,  1, 0, 60),
    ('Tennis',     'Doubles',              2,  2, 0, 60),
    ('Volleyball', '6-a-side',             6,  5, 4, 60)
) AS v(sport, name, players, min_starters, max_subs, duration)
JOIN sports s ON s.name = v.sport
ON CONFLICT (sport_id, name) DO NOTHING;

COMMIT;