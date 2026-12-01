-- W7-M6-03: Privacy export/erase orchestration, retention reasons, and anti-replay tombstones.
-- Each service owns only its own schema; Profile coordinates via owner HTTP APIs (no cross-service DB).
BEGIN;
DO $$ BEGIN
    IF current_database() <> 'aura_dev' THEN RAISE EXCEPTION 'Run this migration only on aura_dev'; END IF;
END $$;

SET LOCAL ROLE aura_profile_migrator;

CREATE TABLE IF NOT EXISTS profile.privacy_requests (
    request_id uuid PRIMARY KEY,
    account_id uuid NOT NULL,
    kind varchar(24) NOT NULL CHECK (kind IN ('ACCESS_EXPORT', 'ERASE')),
    reason varchar(1000) NOT NULL CHECK (length(btrim(reason)) >= 1),
    status varchar(24) NOT NULL CHECK (status IN ('PENDING', 'PROCESSING', 'COMPLETED', 'PARTIAL', 'REJECTED')),
    retention_reasons jsonb NOT NULL DEFAULT '[]'::jsonb CHECK (jsonb_typeof(retention_reasons) = 'array'),
    export_bundle jsonb,
    idempotency_key varchar(128),
    payload_sha256 varchar(64),
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NOT NULL DEFAULT now(),
    completed_at timestamptz
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_privacy_requests_idempotency
    ON profile.privacy_requests (account_id, kind, idempotency_key)
    WHERE idempotency_key IS NOT NULL;

CREATE INDEX IF NOT EXISTS ix_privacy_requests_account_created
    ON profile.privacy_requests (account_id, created_at DESC);

CREATE INDEX IF NOT EXISTS ix_privacy_requests_pending
    ON profile.privacy_requests (created_at, request_id)
    WHERE status IN ('PENDING', 'PROCESSING');

CREATE TABLE IF NOT EXISTS profile.privacy_tombstones (
    tombstone_id uuid PRIMARY KEY,
    account_id uuid NOT NULL,
    subject_kind varchar(32) NOT NULL CHECK (subject_kind IN ('ACCOUNT', 'CAMERA_GRANT', 'PATIENT')),
    subject_id uuid NOT NULL,
    request_id uuid NOT NULL,
    reason varchar(64) NOT NULL,
    erased_at timestamptz NOT NULL DEFAULT now(),
    UNIQUE (subject_kind, subject_id)
);

CREATE INDEX IF NOT EXISTS ix_profile_privacy_tombstones_account
    ON profile.privacy_tombstones (account_id, erased_at DESC);

REVOKE ALL ON profile.privacy_requests, profile.privacy_tombstones FROM PUBLIC, aura_profile_app;
GRANT SELECT, INSERT, UPDATE ON profile.privacy_requests TO aura_profile_app;
GRANT SELECT, INSERT ON profile.privacy_tombstones TO aura_profile_app;

RESET ROLE;

SET LOCAL ROLE aura_billing_migrator;

CREATE TABLE IF NOT EXISTS billing.privacy_tombstones (
    account_id uuid PRIMARY KEY,
    request_id uuid NOT NULL,
    retention_reason varchar(64) NOT NULL DEFAULT 'BILLING_LEDGER_RETENTION',
    erased_at timestamptz NOT NULL DEFAULT now()
);

REVOKE ALL ON billing.privacy_tombstones FROM PUBLIC, aura_billing_app;
GRANT SELECT, INSERT ON billing.privacy_tombstones TO aura_billing_app;

RESET ROLE;

SET LOCAL ROLE aura_notification_migrator;

CREATE TABLE IF NOT EXISTS notification.privacy_tombstones (
    account_id uuid PRIMARY KEY,
    request_id uuid NOT NULL,
    erased_at timestamptz NOT NULL DEFAULT now()
);

REVOKE ALL ON notification.privacy_tombstones FROM PUBLIC, aura_notification_app;
GRANT SELECT, INSERT ON notification.privacy_tombstones TO aura_notification_app;

RESET ROLE;

COMMIT;
