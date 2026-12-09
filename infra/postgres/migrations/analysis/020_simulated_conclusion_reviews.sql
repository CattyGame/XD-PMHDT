BEGIN;
-- Simulation reviews are excluded from clinical reviews, feedback and model-training labels.
CREATE TABLE IF NOT EXISTS analysis.simulated_conclusion_reviews (
    image_id uuid NOT NULL,
    source_result_id uuid PRIMARY KEY,
    review_id uuid NOT NULL UNIQUE,
    version integer NOT NULL CHECK(version>=1),
    doctor_id uuid NOT NULL,
    decision text NOT NULL CHECK(decision IN ('CONFIRMED','AMENDED')),
    conclusion text NOT NULL CHECK(length(trim(conclusion)) BETWEEN 1 AND 2000),
    recommendation text NOT NULL CHECK(length(trim(recommendation)) BETWEEN 1 AND 2000),
    created_at timestamptz NOT NULL DEFAULT now(),
    FOREIGN KEY(image_id) REFERENCES analysis.images(id) ON DELETE CASCADE,
    FOREIGN KEY(source_result_id) REFERENCES analysis.analysis_results(id) ON DELETE CASCADE
);
GRANT SELECT,INSERT,UPDATE ON analysis.simulated_conclusion_reviews TO aura_analysis_app;
COMMIT;