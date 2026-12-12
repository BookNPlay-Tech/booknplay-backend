-- Update country defaults
ALTER TABLE users
    ALTER COLUMN country_code SET DEFAULT 'IN';

ALTER TABLE arenas
    ALTER COLUMN country_code SET DEFAULT 'IN';

-- Update currency defaults
ALTER TABLE arena_settings
    ALTER COLUMN default_currency SET DEFAULT 'INR';

ALTER TABLE court_pricing
    ALTER COLUMN currency_code SET DEFAULT 'INR';

ALTER TABLE bookings
    ALTER COLUMN currency_code SET DEFAULT 'INR';

ALTER TABLE payment_transactions
    ALTER COLUMN currency_code SET DEFAULT 'INR';

ALTER TABLE challenge_proposals
    ALTER COLUMN currency_code SET DEFAULT 'INR';

ALTER TABLE match_contributions
    ALTER COLUMN currency_code SET DEFAULT 'INR';

-- Update timezone default
ALTER TABLE arenas
    ALTER COLUMN timezone_id SET DEFAULT 'Asia/Kolkata';
