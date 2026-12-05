-- Add an explicit terminal operational disposition for outcomes that cannot be proven safe.
BEGIN;
ALTER TABLE analysis.upload_recovery_attempts
    ADD COLUMN IF NOT EXISTS hold_reason varchar(64) NULL;
ALTER TABLE analysis.upload_recovery_attempts
    DROP CONSTRAINT IF EXISTS upload_recovery_attempts_phase_check;
ALTER TABLE analysis.upload_recovery_attempts
    ADD CONSTRAINT upload_recovery_attempts_phase_check
    CHECK (phase IN ('PENDING','ABORTING','ABORTED','ACCEPTED','HOLD'));
ALTER TABLE analysis.upload_recovery_attempts
    DROP CONSTRAINT IF EXISTS ck_upload_recovery_hold_reason;
ALTER TABLE analysis.upload_recovery_attempts
    ADD CONSTRAINT ck_upload_recovery_hold_reason
    CHECK ((phase='HOLD') = (hold_reason IS NOT NULL));
DO $$ BEGIN
    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname='aura_analysis_app') THEN
        GRANT UPDATE (hold_reason) ON analysis.upload_recovery_attempts TO aura_analysis_app;
    END IF;
END $$;
COMMIT;
