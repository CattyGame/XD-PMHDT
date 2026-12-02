-- W7-M6-03 follow-up: durable pending device-token deletion outbox for post-restore and unresolved-UID cleanup.
BEGIN;
DO $$ BEGIN
    IF current_database() <> 'aura_dev' THEN RAISE EXCEPTION 'Run this migration only on aura_dev'; END IF;
END $$;

SET LOCAL ROLE aura_notification_migrator;

CREATE TABLE IF NOT EXISTS notification.privacy_token_deletions (
    account_id uuid PRIMARY KEY,
    request_id uuid NOT NULL,
    completed_at timestamptz NULL,
    attempts integer NOT NULL DEFAULT 0 CHECK (attempts >= 0),
    last_error text NULL,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE INDEX IF NOT EXISTS ix_notification_privacy_token_deletions_pending
    ON notification.privacy_token_deletions (created_at, account_id)
    WHERE completed_at IS NULL;

REVOKE ALL ON notification.privacy_token_deletions FROM PUBLIC, aura_notification_app;
GRANT SELECT, INSERT, UPDATE ON notification.privacy_token_deletions TO aura_notification_app;

RESET ROLE;

COMMIT;
