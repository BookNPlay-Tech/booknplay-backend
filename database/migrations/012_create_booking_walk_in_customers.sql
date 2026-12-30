-- 012_create_booking_walk_in_customers.sql
-- Module: Handler offline/walk-in booking support

BEGIN;

CREATE TABLE booking_walk_in_customers (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    booking_id BIGINT NOT NULL UNIQUE,

    customer_name VARCHAR(150) NOT NULL,
    customer_phone VARCHAR(20) NOT NULL,
    notes VARCHAR(500),

    created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),

    CONSTRAINT fk_booking_walk_in_customers_booking
        FOREIGN KEY (booking_id)
            REFERENCES bookings(id)
            ON DELETE CASCADE
);

CREATE INDEX idx_booking_walk_in_customers_booking
    ON booking_walk_in_customers (booking_id);

COMMIT;
