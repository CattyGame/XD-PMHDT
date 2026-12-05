import copy
import json
from pathlib import Path
import sys
import tempfile
import contextlib
import io
import subprocess
import unittest
from unittest.mock import patch

SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parents[1]
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

import verify_sprint7_entry_gate as gate


class Sprint7EntryGateTests(unittest.TestCase):
    def setUp(self) -> None:
        self.config = json.loads((SCRIPT_DIR / "sprint7-entry-gate.json").read_text(encoding="utf-8"))
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        evidence = Path(self.temp.name) / "check.log"
        evidence.write_text("unit fixture: actual release proof is supplied by CI, not this test")
        record = gate.ccm.file_record(evidence, REPO_ROOT)
        registry = Path(self.temp.name) / 'registry.json'
        registry.write_text('{"unitFixtureOnly":true}')
        policy = patch.object(gate.ccm, 'current_serving_policy', return_value=(gate.ccm.registry_digest(registry.read_bytes()), {'unit-model':record['sha256']}))
        policy.start();self.addCleanup(policy.stop)
        self.candidate = {
            "schemaVersion": "1.0", "git": {"sha": "a" * 40, "dirty": False}, "mode": "TEST", "releaseReady": True,
            "evidenceRunIds": ["unit-fixture"],
            "checks": {name: {"status": "PASS", "source": "OPERATOR_OR_CI_STEP_STATUS", "artifact": record}
                       for name in gate.REQUIRED_CHECKS},
            "images": [{"component": name, "status": "INSPECTED", "imageId": "sha256:" + "b" * 64,
                        "sourceRevision": "a" * 40, "sourceTree": "c" * 40}
                       for name in gate.ccm.REQUIRED_IMAGES],
            "migrations": gate.ccm.migration_plan(REPO_ROOT),
            "initializer": gate.ccm.file_record(REPO_ROOT / "scripts/dev/Initialize-AuraDevDatabase.ps1", REPO_ROOT),
            "contracts": [gate.ccm.file_record(p, REPO_ROOT) for p in sorted((REPO_ROOT / "contracts").rglob("*")) if p.is_file()],
            "dependencyInputs": [record], "modelConfiguration": [record], "modelArtifacts": [record],
            "servingRegistry": gate.ccm.file_record(registry, REPO_ROOT),
        }
        trx = Path(self.temp.name) / "unit-fixture.trx"
        trx.write_text('<TestRun><ResultSummary><Counters total="1" passed="1" failed="0" notExecuted="0" /></ResultSummary></TestRun>')
        for name in gate.TRX_REQUIRED_CHECKS:
            self.candidate["checks"][name] = {"status": "PASS", "source": "TRX_COUNTERS", "artifacts": [gate.ccm.file_record(trx, REPO_ROOT)]}
        git = patch.object(gate, "git_info", return_value={"headSha": "a" * 40, "treeSha": "c" * 40, "dirty": False})
        git.start()
        self.addCleanup(git.stop)

    def test_empty_checks_cannot_pass_after_blockers_are_resolved(self) -> None:
        resolved = copy.deepcopy(self.config)
        resolved["blockersAndGaps"] = []
        report = gate.evaluate_gate(REPO_ROOT, resolved, {})
        self.assertNotEqual(report["entryGateStatus"], "PASS")

    def test_external_evidence_keeps_its_resolvable_path(self) -> None:
        record = self.candidate["checks"]["frontend-tests"]["artifact"]
        self.assertTrue(Path(record["path"]).is_absolute())

    def test_operator_pass_strings_without_candidate_evidence_cannot_pass(self) -> None:
        resolved = copy.deepcopy(self.config)
        resolved["blockersAndGaps"] = []
        report = gate.evaluate_gate(REPO_ROOT, resolved, {name: "PASS" for name in gate.ccm.REQUIRED_CHECKS})
        self.assertNotEqual(report["entryGateStatus"], "PASS")

    def test_current_repo_has_all_contracts_workflows_and_role_tests(self) -> None:
        report = gate.evaluate_gate(REPO_ROOT, self.config, {"frontend-tests": "PASS"}, self.candidate)
        self.assertEqual(report["errors"], [])
        self.assertGreater(report["migrationCount"], 0)
        self.assertIn(report["entryGateStatus"], ("BLOCKED", "PASS"))
        for role in ("PATIENT", "DOCTOR", "CLINIC_ADMIN", "SYSTEM_ADMIN"):
            self.assertTrue(
                all(item["exists"] for item in report["roleCoverage"][role]),
                f"Missing test coverage file for role {role}",
            )

    def test_skipped_required_check_never_passes(self) -> None:
        report = gate.evaluate_gate(REPO_ROOT, self.config, {"adr005-postgres": "SKIP"})
        self.assertEqual(report["entryGateStatus"], "FAIL")
        self.assertTrue(any("not PASS" in err for err in report["errors"]))

    def test_closing_scrum373_or_passing_oct_fails_invariant(self) -> None:
        mutated = copy.deepcopy(self.config)
        mutated["scopeV2"]["scientificGate"]["status"] = "CLOSED"
        report = gate.evaluate_gate(REPO_ROOT, mutated)
        self.assertEqual(report["entryGateStatus"], "FAIL")
        self.assertTrue(any("SCRUM-373" in err for err in report["errors"]))

    def test_open_blocker_keeps_gate_blocked_never_pass(self) -> None:
        mutated = copy.deepcopy(self.config)
        mutated["blockersAndGaps"] = [
            {
                "code": "W6-M6-04",
                "jira": "SCRUM-396",
                "owner": "M6",
                "status": "OPEN",
                "scopeReductionPlan": "Move to Sprint 7 QA window if prerequisite misses freeze.",
            }
        ]
        report = gate.evaluate_gate(REPO_ROOT, mutated, {"frontend-tests": "PASS"}, self.candidate)
        self.assertEqual(report["entryGateStatus"], "BLOCKED")
        self.assertEqual(len(report["openBlockers"]), 1)

    def test_complete_matching_candidate_can_pass_when_blockers_are_resolved(self) -> None:
        self.config["blockersAndGaps"] = []
        self.config["defects"] = []
        self.assertEqual(gate.evaluate_gate(REPO_ROOT, self.config, candidate_manifest=self.candidate)["entryGateStatus"], "PASS")

    def test_open_p1_defect_keeps_gate_blocked(self) -> None:
        self.config["blockersAndGaps"] = []
        self.config["defects"] = [
            {
                "code": "S7-PRIVACY-DB-RETEST",
                "severity": "P1",
                "owner": "M6",
                "status": "OPEN",
                "scopeReductionPlan": "Run isolated Postgres tests before closing.",
            }
        ]
        report = gate.evaluate_gate(REPO_ROOT, self.config, candidate_manifest=self.candidate)
        self.assertEqual(report["entryGateStatus"], "BLOCKED")
        self.assertEqual(len(report["openP0P1Defects"]), 1)

    def test_missing_skipped_changed_evidence_and_wrong_candidate_never_pass(self) -> None:
        self.config["blockersAndGaps"] = []
        for mutation in ("missing", "skip", "hash", "sha", "migration", "contracts", "images"):
            candidate = copy.deepcopy(self.candidate)
            if mutation == "missing": del candidate["checks"]["frontend-tests"]
            elif mutation == "skip": candidate["checks"]["frontend-tests"]["status"] = "SKIP"
            elif mutation == "hash": candidate["checks"]["frontend-tests"]["artifact"]["sha256"] = "0" * 64
            elif mutation == "sha": candidate["git"]["sha"] = "d" * 40
            elif mutation == "migration": candidate["migrations"] = []
            elif mutation == "contracts": candidate["contracts"] = []
            elif mutation == "images": candidate["images"] = []
            with self.subTest(mutation=mutation):
                self.assertEqual(gate.evaluate_gate(REPO_ROOT, self.config, candidate_manifest=candidate)["entryGateStatus"], "FAIL")

    def test_dirty_tree_never_passes_even_with_matching_sha(self) -> None:
        self.config["blockersAndGaps"] = []
        with patch.object(gate, "git_info", return_value={"headSha": "a" * 40, "dirty": True}):
            self.assertEqual(gate.evaluate_gate(REPO_ROOT, self.config, candidate_manifest=self.candidate)["entryGateStatus"], "FAIL")

    def test_unrelated_or_unlabelled_images_cannot_satisfy_candidate_identity(self) -> None:
        self.config["blockersAndGaps"] = []
        for revision in (None, "d" * 40):
            candidate = copy.deepcopy(self.candidate)
            candidate["images"][0]["sourceRevision"] = revision
            with self.subTest(revision=revision):
                self.assertEqual(gate.evaluate_gate(REPO_ROOT, self.config, candidate_manifest=candidate)["entryGateStatus"], "FAIL")

    def test_required_database_tests_cannot_be_replaced_by_an_operator_pass_log(self) -> None:
        self.config["blockersAndGaps"] = []
        row = self.candidate["checks"]["analysis-tests"]
        row["source"] = "OPERATOR_OR_CI_STEP_STATUS"
        row["artifact"] = self.candidate["checks"]["frontend-tests"]["artifact"]
        self.assertEqual(gate.evaluate_gate(REPO_ROOT, self.config, candidate_manifest=self.candidate)["entryGateStatus"], "FAIL")

    def test_generator_does_not_claim_ready_without_models_or_actual_database_results(self) -> None:
        log = self.candidate["checks"]["frontend-tests"]["artifact"]["path"]
        trx = self.candidate["checks"]["analysis-tests"]["artifacts"][0]["path"]
        def command(*args):
            return subprocess.CompletedProcess(args, 0, "a" * 40 if args[-2:] == ("rev-parse", "HEAD") else "", "")
        for missing in ("models", "trx"):
            output = Path(self.temp.name) / (missing + ".json")
            argv = ["manifest", "--root", str(REPO_ROOT), "--mode", "TEST", "--output", str(output), "--require-release", "--evidence-run-id", "unit-fixture"]
            for name in gate.REQUIRED_CHECKS:
                argv += ["--check", name + "=PASS", "--evidence", name + "=" + log]
                if missing != "trx" and name in gate.TRX_REQUIRED_CHECKS:
                    argv += ["--trx", name + "=" + trx]
            if missing != "models": argv += ["--model-artifact", "unit-model=" + log]
            with self.subTest(missing=missing), patch.object(sys, "argv", argv), patch.object(gate.ccm, "run", side_effect=command), patch.object(gate.ccm, "inspect_image", return_value={"status": "INSPECTED"}), contextlib.redirect_stdout(io.StringIO()):
                self.assertEqual(gate.ccm.main(), 1)
                self.assertFalse(json.loads(output.read_text())["releaseReady"])


if __name__ == "__main__":
    unittest.main()
