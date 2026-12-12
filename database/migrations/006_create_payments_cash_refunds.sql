-- 006_create_payments_cash_refunds.sql
-- Module: Payments, Cash Collection & Refunds

BEGIN;

CREATE TYPE payment_status AS ENUM (
    'Pending',
    'Paid',
    'PartiallyPaid',
    'Failed',
    'Cancelled',
    'Refunded',
    'PartiallyRefunded'
);

CREATE TYPE payment_method AS ENUM (
    'Cash',
    'Card',
    'Online',
    'BankTransfer',
    'Wallet'
);

CREATE TYPE payment_attempt_status AS ENUM (
    'Pending',
    'Processing',
    'Succeeded',
    'Failed',
    'Cancelled'
);

CREATE TYPE refund_status AS ENUM (
    'Pending',
    'Processing',
    'Completed',
    'Failed',
    'Rejected'
);

-- 1. PAYMENTS
CREATE TABLE payments (
                          id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                          booking_id BIGINT NOT NULL,
                          payer_id UUID NOT NULL,
                          status payment_status NOT NULL DEFAULT 'Pending',
                          created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                          updated_at TIMESTAMPTZ,

                          CONSTRAINT uq_payments_booking
                              UNIQUE (booking_id),

                          CONSTRAINT fk_payments_booking
                              FOREIGN KEY (booking_id)
                                  REFERENCES bookings(id)
                                  ON DELETE RESTRICT,

                          CONSTRAINT fk_payments_payer
                              FOREIGN KEY (payer_id)
                                  REFERENCES users(id)
                                  ON DELETE RESTRICT
);


-- 2. PAYMENT TRANSACTIONS

CREATE TABLE payment_transactions (
                                      id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,

                                      payment_id BIGINT,
                                      pool_contribution_id BIGINT,
                                      match_contribution_id BIGINT,

                                      method payment_method NOT NULL,
                                      attempt_number INTEGER NOT NULL,
                                      amount NUMERIC(12,2) NOT NULL,
                                      currency_code CHAR(3) NOT NULL DEFAULT 'AED',
                                      status payment_attempt_status NOT NULL,

                                      gateway_order_id VARCHAR(150),
                                      gateway_payment_id VARCHAR(150),
                                      gateway_signature_verified_at TIMESTAMPTZ,

                                      initiated_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                      captured_at TIMESTAMPTZ,
                                      failed_at TIMESTAMPTZ,
                                      failure_reason VARCHAR(500),

                                      CONSTRAINT fk_payment_transactions_payment
                                          FOREIGN KEY (payment_id)
                                              REFERENCES payments(id)
                                              ON DELETE RESTRICT,

                                      CONSTRAINT ck_payment_transactions_one_obligation
                                          CHECK (
                                              (
                                                  CASE WHEN payment_id IS NOT NULL THEN 1 ELSE 0 END
                                                      +
                                                  CASE WHEN pool_contribution_id IS NOT NULL THEN 1 ELSE 0 END
                                                      +
                                                  CASE WHEN match_contribution_id IS NOT NULL THEN 1 ELSE 0 END
                                                  ) = 1
                                              ),

                                      CONSTRAINT ck_payment_transactions_attempt
                                          CHECK (attempt_number > 0),

                                      CONSTRAINT ck_payment_transactions_amount
                                          CHECK (amount > 0),

                                      CONSTRAINT ck_payment_transactions_captured
                                          CHECK (
                                              captured_at IS NULL
                                                  OR captured_at >= initiated_at
                                              ),

                                      CONSTRAINT ck_payment_transactions_failed
                                          CHECK (
                                              failed_at IS NULL
                                                  OR failed_at >= initiated_at
                                              )
);


-- One attempt number per booking payment.
CREATE UNIQUE INDEX uq_payment_transactions_payment_attempt
    ON payment_transactions(payment_id, attempt_number)
    WHERE payment_id IS NOT NULL;

-- One attempt number per pool contribution.
CREATE UNIQUE INDEX uq_payment_transactions_pool_attempt
    ON payment_transactions(pool_contribution_id, attempt_number)
    WHERE pool_contribution_id IS NOT NULL;

-- One attempt number per match contribution.
CREATE UNIQUE INDEX uq_payment_transactions_match_attempt
    ON payment_transactions(match_contribution_id, attempt_number)
    WHERE match_contribution_id IS NOT NULL;

-- Gateway identifiers must be unique when supplied.
CREATE UNIQUE INDEX uq_payment_transactions_gateway_order
    ON payment_transactions(gateway_order_id)
    WHERE gateway_order_id IS NOT NULL;

CREATE UNIQUE INDEX uq_payment_transactions_gateway_payment
    ON payment_transactions(gateway_payment_id)
    WHERE gateway_payment_id IS NOT NULL;


-- 3. PAYMENT WEBHOOKS

CREATE TABLE payment_webhooks (
                                  id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                                  provider VARCHAR(30) NOT NULL DEFAULT 'Razorpay',
                                  provider_event_id VARCHAR(150) NOT NULL,
                                  payment_transaction_id BIGINT,
                                  event_type VARCHAR(100) NOT NULL,
                                  raw_payload TEXT NOT NULL,
                                  signature_valid BOOLEAN NOT NULL,
                                  received_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                  processed_at TIMESTAMPTZ,
                                  processing_error VARCHAR(1000),

                                  CONSTRAINT uq_payment_webhooks_provider_event
                                      UNIQUE (provider, provider_event_id),

                                  CONSTRAINT fk_payment_webhooks_transaction
                                      FOREIGN KEY (payment_transaction_id)
                                          REFERENCES payment_transactions(id)
                                          ON DELETE RESTRICT,

                                  CONSTRAINT ck_payment_webhooks_processed_at
                                      CHECK (
                                          processed_at IS NULL
                                              OR processed_at >= received_at
                                          )
);

CREATE INDEX idx_payment_webhooks_transaction
    ON payment_webhooks(payment_transaction_id);


-- 4. CASH COLLECTIONS

CREATE TABLE cash_collections (
                                  payment_transaction_id BIGINT PRIMARY KEY,
                                  collected_by UUID NOT NULL,
                                  receipt_reference VARCHAR(100),
                                  collected_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                  reversed_at TIMESTAMPTZ,
                                  reversed_by UUID,
                                  reversal_reason VARCHAR(500),

                                  CONSTRAINT fk_cash_collections_transaction
                                      FOREIGN KEY (payment_transaction_id)
                                          REFERENCES payment_transactions(id)
                                          ON DELETE RESTRICT,

                                  CONSTRAINT fk_cash_collections_collected_by
                                      FOREIGN KEY (collected_by)
                                          REFERENCES users(id)
                                          ON DELETE RESTRICT,

                                  CONSTRAINT fk_cash_collections_reversed_by
                                      FOREIGN KEY (reversed_by)
                                          REFERENCES users(id)
                                          ON DELETE RESTRICT,

                                  CONSTRAINT ck_cash_collections_reversal
                                      CHECK (
                                          (
                                              reversed_at IS NULL
                                                  AND reversed_by IS NULL
                                              )
                                              OR
                                          (
                                              reversed_at IS NOT NULL
                                                  AND reversed_by IS NOT NULL
                                              )
                                          )
);

CREATE INDEX idx_cash_collections_collected_at
    ON cash_collections(collected_at);


-- 5. REFUNDS

CREATE TABLE refunds (
                         id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
                         payment_transaction_id BIGINT NOT NULL,
                         gateway_refund_id VARCHAR(150),
                         amount NUMERIC(12,2) NOT NULL,
                         status refund_status NOT NULL DEFAULT 'Pending',
                         reason VARCHAR(500),
                         requested_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                         completed_at TIMESTAMPTZ,
                         completed_by UUID,

                         CONSTRAINT fk_refunds_payment_transaction
                             FOREIGN KEY (payment_transaction_id)
                                 REFERENCES payment_transactions(id)
                                 ON DELETE RESTRICT,

                         CONSTRAINT fk_refunds_completed_by
                             FOREIGN KEY (completed_by)
                                 REFERENCES users(id)
                                 ON DELETE RESTRICT,

                         CONSTRAINT ck_refunds_amount
                             CHECK (amount > 0),

                         CONSTRAINT ck_refunds_completion
                             CHECK (
                                 (
                                     completed_at IS NULL
                                         AND completed_by IS NULL
                                     )
                                     OR
                                 (
                                     completed_at IS NOT NULL
                                         AND completed_by IS NOT NULL
                                         AND completed_at >= requested_at
                                     )
                                 )
);

CREATE UNIQUE INDEX uq_refunds_gateway_refund
    ON refunds(gateway_refund_id)
    WHERE gateway_refund_id IS NOT NULL;

CREATE INDEX idx_refunds_payment_transaction
    ON refunds(payment_transaction_id);


COMMIT;
