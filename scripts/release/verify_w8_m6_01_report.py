#!/usr/bin/env python3
"""Verify W8-M6-01 coursework report, RTM 62-ID integrity, and V2 scope invariants."""
from __future__ import annotations

import argparse
import json
from pathlib import Path
import re
import sys

REPO_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_REPORT = REPO_ROOT / "docs" / "testing" / "w8_m6_01_coursework_report_and_evidence_index.md"
DEFAULT_SRS = REPO_ROOT / "docs" / "requirements" / "srs_v0.2.md"
DEFAULT_RTM = REPO_ROOT / "docs" / "requirements" / "requirements_traceability_matrix_v0.2.md"
DEFAULT_GATE = REPO_ROOT / "scripts" / "release" / "sprint7-entry-gate.json"
DEFAULT_V2_SUMMARY = REPO_ROOT / "docs" / "benchmarks" / "w8_v2_acceptance_summary.json"

LINK_RE = re.compile(r"\[[^\]]+\]\(([^)]+)\)")
RTM_ROW_RE = re.compile(r"^\|\s*((?:FR|NFR)-\d+)\s*\|")
EXPECTED_IDS = [*(f"FR-{i}" for i in range(1, 40)), *(f"NFR-{i}" for i in range(1, 24))]

FORBIDDEN_REPORT_PATTERNS = (
    (re.compile(r"-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----"), "Credential/private key leak detected"),
    (re.compile(r"scrum-373\s*(?:=|:)\s*(?:closed|pass)", re.IGNORECASE), "SCRUM-373 must never be marked CLOSED or PASS"),
    (re.compile(r"(?<!mô tả\s)(?<!để\s)runtime\s+(?:ai\s+)?luôn\s+mock", re.IGNORECASE), "Runtime AI must not be described as always mock"),
    (re.compile(r"(?:trạng\s+thái|status|rtm)\s*(?::|=)\s*100%\s*(?:fr/nfr\s*)?(?:verified|pass)", re.IGNORECASE), "Do not claim 100% VERIFIED across all FR/NFR"),
    (re.compile(r"oct\s+inference\s*[:=]\s*verified", re.IGNORECASE), "OCT inference must remain DEFERRED"),
)


def check_markdown_links(md_path: Path, root: Path) -> list[str]:
    """Verify every relative markdown link in md_path resolves inside root."""
    errors: list[str] = []
    if not md_path.is_file():
        return [f"Missing markdown file: {md_path}"]
    text = md_path.read_text(encoding="utf-8")
    in_fence = False
    for line_no, line in enumerate(text.splitlines(), 1):
        stripped = line.strip()
        if stripped.startswith("```"):
            in_fence = not in_fence
            continue
        if in_fence:
            continue
        for match in LINK_RE.finditer(line):
            target = match.group(1).strip()
            if not target or target.startswith(("#", "http://", "https://", "mailto:")):
                continue
            rel_part = target.split("#", 1)[0]
            if not rel_part:
                continue
            resolved = (md_path.parent / rel_part).resolve()
            if not resolved.is_relative_to(root.resolve()):
                errors.append(f"{md_path.name}:{line_no}: link escapes repository: {target}")
            elif not resolved.exists():
                errors.append(f"{md_path.name}:{line_no}: broken relative link: {target}")
    return errors


def verify_rtm(rtm_path: Path) -> list[str]:
    """Verify RTM v0.2 covers all 62 unique FR/NFR IDs without forcing deferred items to PASS."""
    errors: list[str] = []
    if not rtm_path.is_file():
        return [f"Missing RTM file: {rtm_path}"]
    lines = rtm_path.read_text(encoding="utf-8").splitlines()
    found_ids: list[str] = []
    rows_by_id: dict[str, str] = {}
    for line in lines:
        match = RTM_ROW_RE.match(line)
        if match:
            req_id = match.group(1)
            found_ids.append(req_id)
            rows_by_id[req_id] = line

    duplicates = sorted({req_id for req_id in found_ids if found_ids.count(req_id) > 1})
    missing = [req_id for req_id in EXPECTED_IDS if req_id not in rows_by_id]
    extra = sorted(set(found_ids) - set(EXPECTED_IDS))
    if duplicates:
        errors.append(f"Duplicate RTM IDs: {duplicates}")
    if missing:
        errors.append(f"Missing RTM IDs: {missing}")
    if extra:
        errors.append(f"Unexpected RTM IDs: {extra}")

    for deferred_id, keyword in (("FR-2", "DEFERRED"), ("NFR-20", "DEFERRED"), ("FR-3", "SCRUM-373")):
        row = rows_by_id.get(deferred_id, "")
        if keyword not in row:
            errors.append(f"RTM row {deferred_id} must explicitly record {keyword}.")
        if "| VERIFIED |" in row:
            errors.append(f"RTM row {deferred_id} must not be forced to VERIFIED.")
    return errors


def verify_w8_m6_01(
    root: Path = REPO_ROOT,
    report_path: Path = DEFAULT_REPORT,
    srs_path: Path = DEFAULT_SRS,
    rtm_path: Path = DEFAULT_RTM,
    gate_path: Path = DEFAULT_GATE,
    v2_summary_path: Path = DEFAULT_V2_SUMMARY,
) -> list[str]:
    """Run all W8-M6-01 report, link, RTM, and V2 invariant validations."""
    errors: list[str] = []
    errors.extend(check_markdown_links(report_path, root))
    errors.extend(check_markdown_links(srs_path, root))
    errors.extend(verify_rtm(rtm_path))

    if report_path.is_file():
        report_text = report_path.read_text(encoding="utf-8")
        for pattern, message in FORBIDDEN_REPORT_PATTERNS:
            if pattern.search(report_text):
                errors.append(f"{report_path.name}: {message}")
        for required_marker in ("NFR-17", "NFR-18", "NFR-23", "SCRUM-373", "SCRUM-415", "TC-W8-M6-01"):
            if required_marker not in report_text:
                errors.append(f"{report_path.name}: missing required marker {required_marker}")
        if not (root / "docs" / "design" / "sad_v1.0.md").is_file() and "UNMERGED" not in report_text:
            errors.append("W8-M1-03 (sad_v1.0.md) is not merged on this branch and must be labeled UNMERGED.")

    if gate_path.is_file():
        gate = json.loads(gate_path.read_text(encoding="utf-8"))
        sci = gate.get("scopeV2", {}).get("scientificGate", {})
        if sci.get("jira") != "SCRUM-373" or sci.get("status") != "OPEN" or sci.get("autoCloseAllowed") is not False:
            errors.append("sprint7-entry-gate.json must keep SCRUM-373 OPEN with autoCloseAllowed=false.")

    if v2_summary_path.is_file():
        summary = json.loads(v2_summary_path.read_text(encoding="utf-8"))
        sci = summary.get("scientificValidation", {})
        if sci.get("scientificGateScrum373", {}).get("status") != "OPEN_NOT_PASSED" or sci.get("autoCloseScrum373Allowed") is not False:
            errors.append("w8_v2_acceptance_summary.json must keep SCRUM-373 OPEN_NOT_PASSED with autoCloseScrum373Allowed=false.")

    return errors


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=REPO_ROOT)
    parser.add_argument("--report", type=Path)
    parser.add_argument("--verify", action="store_true")
    args = parser.parse_args()

    root = args.root.resolve()
    report = args.report.resolve() if args.report else root / "docs" / "testing" / "w8_m6_01_coursework_report_and_evidence_index.md"
    errors = verify_w8_m6_01(
        root=root,
        report_path=report,
        srs_path=root / "docs" / "requirements" / "srs_v0.2.md",
        rtm_path=root / "docs" / "requirements" / "requirements_traceability_matrix_v0.2.md",
        gate_path=root / "scripts" / "release" / "sprint7-entry-gate.json",
        v2_summary_path=root / "docs" / "benchmarks" / "w8_v2_acceptance_summary.json",
    )
    if errors:
        for err in errors:
            print(f"FAIL: {err}", file=sys.stderr)
        return 1
    print("PASS: W8-M6-01 report links, 62-ID RTM integrity, and V2/SCRUM-373 invariants verified.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
