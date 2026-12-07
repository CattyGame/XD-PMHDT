BEGIN;

ALTER TABLE analysis.doctor_reviews
    ADD COLUMN IF NOT EXISTS clinical_review jsonb NULL;

-- A structured correction records the doctor's finding without inventing a clinical risk grade.
ALTER TABLE analysis.doctor_reviews DROP CONSTRAINT IF EXISTS ck_reviews_correction;
ALTER TABLE analysis.doctor_reviews ADD CONSTRAINT ck_reviews_correction CHECK (
    (is_approved AND corrected_risk_level IS NULL)
    OR (NOT is_approved AND (corrected_risk_level IS NOT NULL OR clinical_review IS NOT NULL)
        AND length(btrim(coalesce(reason, ''))) > 0));

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'ck_reviews_clinical_review'
          AND conrelid = 'analysis.doctor_reviews'::regclass
    ) THEN
        ALTER TABLE analysis.doctor_reviews ADD CONSTRAINT ck_reviews_clinical_review CHECK (
            clinical_review IS NULL OR coalesce(
                jsonb_typeof(clinical_review) = 'object'
                AND clinical_review->>'drFinding' IN ('DR', 'NO_DR', 'UNDETERMINED')
                AND (NOT is_approved OR clinical_review->>'drFinding' IN ('DR', 'NO_DR'))
                AND jsonb_typeof(clinical_review->'conclusion') = 'string'
                AND length(btrim(clinical_review->>'conclusion')) BETWEEN 1 AND 2000
                AND jsonb_typeof(clinical_review->'recommendation') = 'string'
                AND length(btrim(clinical_review->>'recommendation')) BETWEEN 1 AND 2000
                AND jsonb_typeof(clinical_review->'aiResultVersion') = 'number'
                AND clinical_review->>'aiResultVersion' ~ '^[1-9][0-9]*$'
                AND clinical_review->>'cdsVersion' = 'aura-cds-dr-v1', false));
    END IF;
END
$$;

COMMIT;
