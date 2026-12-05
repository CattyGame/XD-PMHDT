-- HOLD retains an interrupted abort's reason for exact replay and audit.
BEGIN;
ALTER TABLE analysis.upload_recovery_attempts
    DROP CONSTRAINT IF EXISTS upload_recovery_attempts_check;
ALTER TABLE analysis.upload_recovery_attempts
    DROP CONSTRAINT IF EXISTS ck_upload_recovery_abort_provenance;
ALTER TABLE analysis.upload_recovery_attempts
    ADD CONSTRAINT ck_upload_recovery_abort_provenance
    CHECK (phase='HOLD' OR ((phase IN ('ABORTING','ABORTED')) = (abort_reason IS NOT NULL)));
ALTER TABLE analysis.upload_recovery_attempts
    DROP CONSTRAINT IF EXISTS ck_upload_recovery_hold_reason_format;
ALTER TABLE analysis.upload_recovery_attempts
    ADD CONSTRAINT ck_upload_recovery_hold_reason_format
    CHECK (hold_reason IS NULL OR hold_reason ~ '^[A-Za-z0-9_]{1,64}$');
COMMIT;
