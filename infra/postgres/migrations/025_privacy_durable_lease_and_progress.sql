-- W7-M6-03 hardening: durable lease, backoff, per-owner progress on privacy_requests,
-- and least-privilege owner-controlled consultation message redaction in notification.
BEGIN;
DO $$ BEGIN
    IF current_database() <> 'aura_dev' THEN RAISE EXCEPTION 'Run this migration only on aura_dev'; END IF;
END $$;

SET LOCAL ROLE aura_profile_migrator;

ALTER TABLE profile.privacy_requests
    ADD COLUMN IF NOT EXISTS lease_id uuid NULL,
    ADD COLUMN IF NOT EXISTS lease_until timestamptz NULL,
    ADD COLUMN IF NOT EXISTS attempts integer NOT NULL DEFAULT 0 CHECK (attempts >= 0),
    ADD COLUMN IF NOT EXISTS next_attempt_at timestamptz NOT NULL DEFAULT now(),
    ADD COLUMN IF NOT EXISTS owner_progress jsonb NOT NULL DEFAULT '{}'::jsonb CHECK (jsonb_typeof(owner_progress) = 'object'),
    ADD COLUMN IF NOT EXISTS last_error_code varchar(64) NULL,
    ADD COLUMN IF NOT EXISTS export_expires_at timestamptz NULL;

DROP INDEX IF EXISTS profile.ix_privacy_requests_pending;
CREATE INDEX IF NOT EXISTS ix_privacy_requests_pending
    ON profile.privacy_requests (next_attempt_at, created_at, request_id)
    WHERE status IN ('PENDING', 'PROCESSING');

REVOKE ALL ON profile.privacy_requests, profile.privacy_tombstones FROM PUBLIC, aura_profile_app;
GRANT SELECT, INSERT, UPDATE ON profile.privacy_requests TO aura_profile_app;
GRANT SELECT, INSERT ON profile.privacy_tombstones TO aura_profile_app;

RESET ROLE;

SET LOCAL ROLE aura_notification_migrator;

CREATE OR REPLACE FUNCTION notification.erase_account_consultation_messages(target_account_id uuid)
RETURNS integer
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog, notification
AS $$
DECLARE
    affected_rows integer;
BEGIN
    IF target_account_id IS NULL OR target_account_id = '00000000-0000-0000-0000-000000000000'::uuid THEN
        RAISE EXCEPTION 'Valid target_account_id is required';
    END IF;

    UPDATE notification.consultation_messages
    SET body_text = '[ERASED]'
    WHERE sender_account_id = target_account_id
      AND body_text <> '[ERASED]';

    GET DIAGNOSTICS affected_rows = ROW_COUNT;
    RETURN affected_rows;
END;
$$;

ALTER FUNCTION notification.erase_account_consultation_messages(uuid) OWNER TO aura_notification_migrator;
REVOKE ALL ON FUNCTION notification.erase_account_consultation_messages(uuid) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION notification.erase_account_consultation_messages(uuid) TO aura_notification_app;

GRANT SELECT, DELETE ON notification.device_registrations TO aura_notification_app;
GRANT SELECT, DELETE ON notification.inbox_items TO aura_notification_app;
GRANT SELECT, DELETE ON notification.delivery_jobs TO aura_notification_app;
GRANT SELECT, DELETE ON notification.consultation_read_cursors TO aura_notification_app;

RESET ROLE;

COMMIT;
