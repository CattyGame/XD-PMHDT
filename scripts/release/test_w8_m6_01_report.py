"""Unit tests for W8-M6-01 coursework report and evidence index verification (TC-W8-M6-01)."""
from __future__ import annotations

import copy
import json
from pathlib import Path
import shutil
import sys
import tempfile
import unittest

SCRIPT_DIR = Path(__file__).resolve().parent
REPO_ROOT = SCRIPT_DIR.parents[1]
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

import verify_w8_m6_01_report as verifier


class W8M601ReportTests(unittest.TestCase):
    """Positive checks first, followed by fail-closed negative controls."""

    def test_01_positive_current_repo_passes(self) -> None:
        errors = verifier.verify_w8_m6_01(REPO_ROOT)
        self.assertEqual(errors, [])

    def _copy_fixture_subset(self, tmp_root: Path) -> dict[str, Path]:
        rel_files = (
            "docs/testing/w8_m6_01_coursework_report_and_evidence_index.md",
            "docs/requirements/srs_v0.2.md",
            "docs/requirements/requirements_traceability_matrix_v0.2.md",
            "scripts/release/sprint7-entry-gate.json",
            "docs/benchmarks/w8_v2_acceptance_summary.json",
        )
        for rel in rel_files:
            src = REPO_ROOT / rel
            dst = tmp_root / rel
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(src, dst)
        return {rel: tmp_root / rel for rel in rel_files}

    def test_02_negative_broken_link_fails(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_root = Path(tmp)
            paths = self._copy_fixture_subset(tmp_root)
            report = paths["docs/testing/w8_m6_01_coursework_report_and_evidence_index.md"]
            report.write_text(
                report.read_text(encoding="utf-8") + "\n- Broken: [missing](../nonexistent/ghost.md)\n",
                encoding="utf-8",
            )
            errors = verifier.check_markdown_links(report, tmp_root)
            self.assertTrue(any("broken relative link" in err for err in errors))

    def test_03_negative_scrum373_closed_or_credential_leak_fails(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_root = Path(tmp)
            paths = self._copy_fixture_subset(tmp_root)
            report = paths["docs/testing/w8_m6_01_coursework_report_and_evidence_index.md"]
            original = report.read_text(encoding="utf-8")

            report.write_text(original + "\nSCRUM-373: CLOSED\n", encoding="utf-8")
            errors = verifier.verify_w8_m6_01(
                root=REPO_ROOT,
                report_path=report,
                srs_path=paths["docs/requirements/srs_v0.2.md"],
                rtm_path=paths["docs/requirements/requirements_traceability_matrix_v0.2.md"],
                gate_path=paths["scripts/release/sprint7-entry-gate.json"],
                v2_summary_path=paths["docs/benchmarks/w8_v2_acceptance_summary.json"],
            )
            self.assertTrue(any("SCRUM-373" in err for err in errors))

            report.write_text(original + "\n-----BEGIN PRIVATE KEY-----\n", encoding="utf-8")
            errors = verifier.verify_w8_m6_01(
                root=REPO_ROOT,
                report_path=report,
                srs_path=paths["docs/requirements/srs_v0.2.md"],
                rtm_path=paths["docs/requirements/requirements_traceability_matrix_v0.2.md"],
                gate_path=paths["scripts/release/sprint7-entry-gate.json"],
                v2_summary_path=paths["docs/benchmarks/w8_v2_acceptance_summary.json"],
            )
            self.assertTrue(any("Credential/private key leak" in err for err in errors))

            report.write_text(original + "\nRTM: 100% VERIFIED.\n", encoding="utf-8")
            errors = verifier.verify_w8_m6_01(
                root=REPO_ROOT,
                report_path=report,
                srs_path=paths["docs/requirements/srs_v0.2.md"],
                rtm_path=paths["docs/requirements/requirements_traceability_matrix_v0.2.md"],
                gate_path=paths["scripts/release/sprint7-entry-gate.json"],
                v2_summary_path=paths["docs/benchmarks/w8_v2_acceptance_summary.json"],
            )
            self.assertTrue(any("100% VERIFIED" in err for err in errors))

    def test_04_negative_missing_rtm_id_or_closed_gate_fails(self) -> None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_root = Path(tmp)
            paths = self._copy_fixture_subset(tmp_root)
            rtm = paths["docs/requirements/requirements_traceability_matrix_v0.2.md"]
            filtered = "\n".join(line for line in rtm.read_text(encoding="utf-8").splitlines() if not line.startswith("| NFR-23 |"))
            rtm.write_text(filtered + "\n", encoding="utf-8")
            self.assertTrue(any("NFR-23" in err for err in verifier.verify_rtm(rtm)))

            gate = paths["scripts/release/sprint7-entry-gate.json"]
            gate_data = copy.deepcopy(json.loads(gate.read_text(encoding="utf-8")))
            gate_data["scopeV2"]["scientificGate"]["autoCloseAllowed"] = True
            gate.write_text(json.dumps(gate_data), encoding="utf-8")
            errors = verifier.verify_w8_m6_01(
                root=REPO_ROOT,
                report_path=paths["docs/testing/w8_m6_01_coursework_report_and_evidence_index.md"],
                srs_path=paths["docs/requirements/srs_v0.2.md"],
                rtm_path=REPO_ROOT / "docs" / "requirements" / "requirements_traceability_matrix_v0.2.md",
                gate_path=gate,
                v2_summary_path=paths["docs/benchmarks/w8_v2_acceptance_summary.json"],
            )
            self.assertTrue(any("autoCloseAllowed=false" in err for err in errors))


if __name__ == "__main__":
    unittest.main()
