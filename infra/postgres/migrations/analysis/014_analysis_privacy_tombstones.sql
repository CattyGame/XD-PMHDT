-- W7-M6-03: Analysis privacy tombstones so erased blobs/reports/PHI cannot be resurrected on replay/backup.
BEGIN;
DO $$ BEGIN
    IF current_database() <> 'aura_dev' THEN RAISE EXCEPTION 'Run this migration only on aura_dev'; END IF;
END $$;

SET LOCAL ROLE aura_analysis_migrator;

CREATE TABLE IF NOT EXISTS analysis.privacy_tombstones (
    account_id uuid PRIMARY KEY,
    request_id uuid NOT NULL,
    erased_at timestamptz NOT NULL DEFAULT now()
);

REVOKE ALL ON analysis.privacy_tombstones FROM PUBLIC, aura_analysis_app;
GRANT SELECT, INSERT ON analysis.privacy_tombstones TO aura_analysis_app;

RESET ROLE;

COMMIT;
