-- SCRUM-395: generic in-app decisions; source audit remains the durable producer obligation.
BEGIN;
DO $$ BEGIN
    IF current_database() <> 'aura_dev' THEN RAISE EXCEPTION 'Run this migration only on aura_dev'; END IF;
END $$;
SET LOCAL ROLE aura_profile_migrator;
CREATE TABLE IF NOT EXISTS profile.admin_decision_notifications (
    event_id uuid NOT NULL,
    account_id uuid NOT NULL,
    tenant_id uuid,
    title varchar(255) NOT NULL CHECK (title IN ('Trạng thái tài khoản đã được cập nhật', 'Quyền tài khoản đã được cập nhật', 'Trạng thái phòng khám đã được cập nhật')),
    created_at timestamptz NOT NULL DEFAULT now(),
    delivered_at timestamptz,
    PRIMARY KEY(event_id, account_id)
);
CREATE INDEX IF NOT EXISTS ix_admin_decision_pending ON profile.admin_decision_notifications(created_at,event_id,account_id) WHERE delivered_at IS NULL;
REVOKE ALL ON profile.admin_decision_notifications FROM PUBLIC, aura_profile_app;
GRANT SELECT, INSERT ON profile.admin_decision_notifications TO aura_profile_app;
GRANT UPDATE(delivered_at) ON profile.admin_decision_notifications TO aura_profile_app;
RESET ROLE;
SET LOCAL ROLE aura_notification_migrator;
ALTER TABLE notification.inbox_items DROP CONSTRAINT IF EXISTS ck_notification_inbox_items_type;
ALTER TABLE notification.inbox_items ADD CONSTRAINT ck_notification_inbox_items_type
    CHECK (type IN ('ANALYSIS_COMPLETED','ANALYSIS_FAILED','PAYMENT_SUCCESS','CONSULTATION_MESSAGE','ADMIN_DECISION'));
ALTER TABLE notification.inbox_items ALTER COLUMN tenant_id DROP NOT NULL;
ALTER TABLE notification.inbox_items DROP CONSTRAINT IF EXISTS ck_notification_tenant_scope;
ALTER TABLE notification.inbox_items ADD CONSTRAINT ck_notification_tenant_scope CHECK (tenant_id IS NOT NULL OR type='ADMIN_DECISION');
COMMIT;
