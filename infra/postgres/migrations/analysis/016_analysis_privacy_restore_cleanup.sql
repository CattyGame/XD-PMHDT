-- W7-M6-03 follow-up: durable Redis batch-cache invalidation outbox for post-restore cleanup.
-- Preserves append-only audit logs, upload recovery audit trail, and clinic-owned records.
BEGIN;
DO $$ BEGIN
    IF current_database() <> 'aura_dev' THEN RAISE EXCEPTION 'Run this migration only on aura_dev'; END IF;
END $$;

SET LOCAL ROLE aura_analysis_migrator;

CREATE TABLE IF NOT EXISTS analysis.privacy_cache_invalidations (
    request_id uuid NOT NULL,
    batch_id uuid NOT NULL,
    invalidated_at timestamptz NULL,
    attempts integer NOT NULL DEFAULT 0 CHECK (attempts >= 0),
    last_error text NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (request_id, batch_id)
);

CREATE INDEX IF NOT EXISTS ix_analysis_privacy_cache_pending
    ON analysis.privacy_cache_invalidations (created_at, request_id, batch_id)
    WHERE invalidated_at IS NULL;

REVOKE ALL ON analysis.privacy_cache_invalidations FROM PUBLIC, aura_analysis_app;
GRANT SELECT, INSERT, UPDATE ON analysis.privacy_cache_invalidations TO aura_analysis_app;

CREATE OR REPLACE FUNCTION analysis.erase_personal_account_data(
    target_account_id uuid,
    target_request_id uuid,
    originals_container varchar(64) DEFAULT 'aura-originals',
    annotations_container varchar(64) DEFAULT 'aura-annotations',
    reports_container varchar(64) DEFAULT 'aura-reports'
)
RETURNS TABLE (
    erased_count integer,
    has_retained_audit boolean,
    has_retained_clinic_or_recovery boolean
)
LANGUAGE plpgsql
SECURITY DEFINER
SET search_path = pg_catalog, analysis
AS $$
DECLARE
    v_req_ids uuid[];
    v_batch_ids uuid[];
    v_image_ids uuid[];
    v_result_ids uuid[];
    v_erased integer := 0;
    v_delta integer := 0;
    v_audit boolean := false;
    v_retained_other boolean := false;
BEGIN
    IF target_account_id IS NULL OR target_account_id = '00000000-0000-0000-0000-000000000000'::uuid
       OR target_request_id IS NULL OR target_request_id = '00000000-0000-0000-0000-000000000000'::uuid THEN
        RAISE EXCEPTION 'Valid target_account_id and target_request_id are required';
    END IF;

    -- 1. Durable tombstone first so concurrent workers/readers block access before purge finishes.
    INSERT INTO analysis.privacy_tombstones (account_id, request_id, erased_at)
    VALUES (target_account_id, target_request_id, now())
    ON CONFLICT (account_id) DO NOTHING;

    -- 2. Scope strictly to self-owned PERSONAL requests/batches (never clinic-owned records).
    SELECT COALESCE(array_agg(r.id), ARRAY[]::uuid[])
    INTO v_req_ids
    FROM analysis.analysis_requests r
    WHERE r.owner_id = target_account_id
      AND r.clinic_context_id IS NULL;

    SELECT COALESCE(array_agg(b.id), ARRAY[]::uuid[])
    INTO v_batch_ids
    FROM analysis.batches b
    WHERE b.owner_id = target_account_id
      AND b.clinic_id IS NULL;

    SELECT COALESCE(array_agg(i.id), ARRAY[]::uuid[])
    INTO v_image_ids
    FROM analysis.images i
    WHERE i.analysis_request_id = ANY(v_req_ids)
       OR (i.batch_id IS NOT NULL AND i.batch_id = ANY(v_batch_ids));

    SELECT COALESCE(array_agg(ar.id), ARRAY[]::uuid[])
    INTO v_result_ids
    FROM analysis.analysis_results ar
    WHERE ar.image_id = ANY(v_image_ids);

    -- 3. Persist blob deletion plan and Redis cache invalidation plan inside the same transaction BEFORE removing DB references.
    IF cardinality(v_batch_ids) > 0 OR cardinality(v_req_ids) > 0 THEN
        INSERT INTO analysis.privacy_cache_invalidations (request_id, batch_id)
        SELECT target_request_id, x.batch_id
        FROM (
            SELECT unnest(v_batch_ids) AS batch_id
            UNION
            SELECT unnest(v_req_ids) AS batch_id
        ) x
        ON CONFLICT (request_id, batch_id) DO NOTHING;
    END IF;

    IF cardinality(v_image_ids) > 0 THEN
        INSERT INTO analysis.privacy_blob_deletions (account_id, request_id, container, object_key)
        SELECT target_account_id, target_request_id, originals_container, i.object_key
        FROM analysis.images i
        WHERE i.id = ANY(v_image_ids)
          AND i.object_key IS NOT NULL
          AND length(btrim(i.object_key)) > 0
        ON CONFLICT (request_id, container, object_key) DO NOTHING;

        INSERT INTO analysis.privacy_blob_deletions (account_id, request_id, container, object_key)
        SELECT target_account_id, target_request_id, annotations_container, ann.object_key
        FROM analysis.annotation_refs ann
        WHERE ann.image_id = ANY(v_image_ids)
          AND ann.object_key IS NOT NULL
          AND length(btrim(ann.object_key)) > 0
        ON CONFLICT (request_id, container, object_key) DO NOTHING;
    END IF;

    INSERT INTO analysis.privacy_blob_deletions (account_id, request_id, container, object_key)
    SELECT target_account_id, target_request_id, reports_container, rs.object_key
    FROM analysis.report_snapshots rs
    WHERE rs.clinic_id IS NULL
      AND (
          rs.requester_id = target_account_id
          OR rs.batch_id = ANY(v_batch_ids)
          OR (rs.analysis_id IS NOT NULL AND rs.analysis_id = ANY(v_image_ids))
      )
      AND rs.object_key IS NOT NULL
      AND length(btrim(rs.object_key)) > 0
    ON CONFLICT (request_id, container, object_key) DO NOTHING;

    -- 4. Delete personal rows in strict FK order.
    DELETE FROM analysis.report_snapshots rs
    WHERE rs.clinic_id IS NULL
      AND (
          rs.requester_id = target_account_id
          OR rs.batch_id = ANY(v_batch_ids)
          OR (rs.analysis_id IS NOT NULL AND rs.analysis_id = ANY(v_image_ids))
      );
    GET DIAGNOSTICS v_delta = ROW_COUNT;
    v_erased := v_erased + v_delta;

    IF cardinality(v_image_ids) > 0 OR cardinality(v_result_ids) > 0 THEN
        DELETE FROM analysis.alert_history ah
        USING analysis.alerts al
        WHERE ah.alert_id = al.id
          AND (al.analysis_id = ANY(v_image_ids) OR al.result_id = ANY(v_result_ids));
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        DELETE FROM analysis.alerts al
        WHERE al.analysis_id = ANY(v_image_ids) OR al.result_id = ANY(v_result_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        DELETE FROM analysis.feedback f
        WHERE f.analysis_id = ANY(v_image_ids) OR f.result_id = ANY(v_result_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        DELETE FROM analysis.doctor_reviews dr
        WHERE dr.image_id = ANY(v_image_ids) OR dr.analysis_result_id = ANY(v_result_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        DELETE FROM analysis.annotation_refs ann
        WHERE ann.image_id = ANY(v_image_ids) OR ann.analysis_result_id = ANY(v_result_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        DELETE FROM analysis.analysis_results ar
        WHERE ar.id = ANY(v_result_ids) OR ar.image_id = ANY(v_image_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;
    END IF;

    IF cardinality(v_req_ids) > 0 OR cardinality(v_image_ids) > 0 THEN
        DELETE FROM analysis.outbox_events oe
        WHERE oe.analysis_request_id = ANY(v_req_ids)
           OR oe.image_id = ANY(v_image_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;
    END IF;

    IF cardinality(v_image_ids) > 0 THEN
        DELETE FROM analysis.jobs j
        WHERE j.image_id = ANY(v_image_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        UPDATE analysis.images i
        SET existing_analysis_id = NULL,
            processing_status = CASE WHEN i.processing_status = 'DUPLICATE' THEN 'FAILED' ELSE i.processing_status END
        WHERE i.existing_analysis_id = ANY(v_image_ids);
    END IF;

    -- Preserve append-only audit_logs rows while clearing nullable FK references to erased images/requests.
    IF cardinality(v_req_ids) > 0 OR cardinality(v_image_ids) > 0 THEN
        UPDATE analysis.audit_logs al
        SET analysis_request_id = CASE WHEN al.analysis_request_id = ANY(v_req_ids) THEN NULL ELSE al.analysis_request_id END,
            image_id = CASE WHEN al.image_id = ANY(v_image_ids) THEN NULL ELSE al.image_id END
        WHERE al.analysis_request_id = ANY(v_req_ids)
           OR al.image_id = ANY(v_image_ids);
    END IF;

    IF cardinality(v_image_ids) > 0 THEN
        DELETE FROM analysis.images i
        WHERE i.id = ANY(v_image_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;
    END IF;

    IF cardinality(v_batch_ids) > 0 THEN
        DELETE FROM analysis.batch_completion_events bce
        WHERE bce.batch_id = ANY(v_batch_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        DELETE FROM analysis.upload_batches ub
        WHERE ub.id = ANY(v_batch_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;

        DELETE FROM analysis.batches b
        WHERE b.id = ANY(v_batch_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;
    END IF;

    IF cardinality(v_req_ids) > 0 THEN
        DELETE FROM analysis.analysis_requests r
        WHERE r.id = ANY(v_req_ids);
        GET DIAGNOSTICS v_delta = ROW_COUNT;
        v_erased := v_erased + v_delta;
    END IF;

    SELECT EXISTS (
        SELECT 1 FROM analysis.audit_logs WHERE actor_id = target_account_id
        UNION ALL
        SELECT 1 FROM analysis.audit_events WHERE payload->>'actorAccountId' = target_account_id::text
    ) INTO v_audit;

    SELECT EXISTS (
        SELECT 1 FROM analysis.upload_recovery_operations WHERE owner_id = target_account_id OR requester_id = target_account_id
        UNION ALL
        SELECT 1 FROM analysis.export_snapshots WHERE actor_id = target_account_id
    ) INTO v_retained_other;

    RETURN QUERY SELECT v_erased, v_audit, v_retained_other;
END;
$$;

ALTER FUNCTION analysis.erase_personal_account_data(uuid, uuid, varchar, varchar, varchar) OWNER TO aura_analysis_migrator;
REVOKE ALL ON FUNCTION analysis.erase_personal_account_data(uuid, uuid, varchar, varchar, varchar) FROM PUBLIC;
GRANT EXECUTE ON FUNCTION analysis.erase_personal_account_data(uuid, uuid, varchar, varchar, varchar) TO aura_analysis_app;

RESET ROLE;

COMMIT;
