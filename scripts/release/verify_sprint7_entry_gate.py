#!/usr/bin/env python3
"""Verify Sprint 6 Feature Freeze and Sprint 7 Entry Gate (W6-M6-03 / SCRUM-397)."""
from __future__ import annotations

import argparse
from datetime import datetime, timezone
import json
import re
from pathlib import Path
import sys

SCRIPT_DIR = Path(__file__).resolve().parent
if str(SCRIPT_DIR) not in sys.path:
    sys.path.insert(0, str(SCRIPT_DIR))

import create_candidate_manifest as ccm

REQUIRED_CHECKS = ccm.REQUIRED_CHECKS
TRX_REQUIRED_CHECKS = ccm.TRX_REQUIRED_CHECKS


def candidate_errors(root: Path, candidate: dict | None, current: dict) -> list[str]:
    if not isinstance(candidate, dict):
        return ["A candidate manifest with required evidence is missing."]
    if any(not isinstance(candidate.get(key), dict) for key in ("git", "checks")) or any(
        not isinstance(candidate.get(key), list) or not all(isinstance(row, dict) for row in candidate[key])
        for key in ("images", "migrations", "contracts", "dependencyInputs", "modelConfiguration", "modelArtifacts")):
        return ["Malformed candidate manifest collections."]
    errors = []
    identity = candidate.get("git", {})
    if current.get("dirty") or not current.get("headSha") or identity.get("sha") != current["headSha"] or identity.get("dirty") is not False:
        errors.append("Candidate SHA must match the clean current working tree.")
    if candidate.get("schemaVersion") != "1.0" or candidate.get("mode") not in ("TEST", "LIVE") or candidate.get("releaseReady") is not True:
        errors.append("Candidate manifest is not release-ready for an explicit TEST/LIVE environment.")
    if not candidate.get("evidenceRunIds"):
        errors.append("Candidate evidence run identity is missing.")

    def verify_file(record: dict) -> bool:
        if not isinstance(record, dict) or not isinstance(record.get("path"), str):
            return False
        fresh = ccm.file_record(root / record["path"], root)
        return fresh.get("exists") is True and fresh.get("sha256") == record.get("sha256") and not fresh.get("lfsPointerOnly")

    checks = candidate.get("checks", {})
    for name in REQUIRED_CHECKS:
        row = checks.get(name, {})
        if not isinstance(row, dict) or row.get("status") != "PASS":
            errors.append(f"Required check not PASS or missing: {name}.")
            continue
        if name in TRX_REQUIRED_CHECKS and row.get("source") != "TRX_COUNTERS":
            errors.append(f"Required database test needs actual TRX counters: {name}.")
            continue
        if row.get("source") == "TRX_COUNTERS":
            artifacts = row.get("artifacts", [])
            if not isinstance(artifacts, list) or not artifacts or not all(verify_file(r) for r in artifacts):
                errors.append(f"Missing or changed TRX evidence: {name}.")
            elif ccm.overall(ccm.trx_records([root / r["path"] for r in artifacts], root)) != "PASS":
                errors.append(f"Required TRX contains skipped/failed checks: {name}.")
        elif row.get("source") != "OPERATOR_OR_CI_STEP_STATUS" or not verify_file(row.get("artifact")):
            errors.append(f"Missing or changed evidence artifact: {name}.")

    images = {r["component"]: r for r in candidate.get("images", []) if isinstance(r.get("component"), str)}
    if any(images.get(name, {}).get("status") != "INSPECTED" or
           not isinstance(images.get(name, {}).get("imageId"), str) or
           not re.fullmatch(r"sha256:[0-9a-f]{64}", images[name]["imageId"]) for name in ccm.REQUIRED_IMAGES):
        errors.append("Required candidate image identities are missing.")
    if any(images.get(name, {}).get("sourceRevision") != current.get("headSha") or
           images.get(name, {}).get("sourceTree") != current.get("treeSha") for name in ccm.REQUIRED_IMAGES):
        errors.append("Candidate images were not built for the current source revision/tree.")
    if candidate.get("migrations") != ccm.migration_plan(root):
        errors.append("Candidate migration plan differs from current source.")
    initializer = candidate.get("initializer", {})
    if initializer != ccm.file_record(root / "scripts/dev/Initialize-AuraDevDatabase.ps1", root):
        errors.append("Candidate initializer differs from current source.")
    for group in ("contracts", "dependencyInputs", "modelConfiguration", "modelArtifacts"):
        records = candidate.get(group, [])
        if not records or not all(verify_file(record) for record in records):
            errors.append(f"Missing or changed candidate inputs: {group}.")
    expected_contracts = {str(p.relative_to(root)).replace("\\", "/") for p in (root / "contracts").rglob("*") if p.is_file()}
    if {r.get("path") for r in candidate.get("contracts", [])} != expected_contracts:
        errors.append("Candidate contract inventory is incomplete.")
    errors.extend(ccm.serving_artifact_errors(candidate))
    return errors


def git_info(root: Path) -> dict:
    head = ccm.run(root, "git", "rev-parse", "HEAD")
    tree = ccm.run(root, "git", "rev-parse", "HEAD^{tree}")
    status = ccm.run(root, "git", "status", "--porcelain")
    return {
        "headSha": head.stdout.strip() if head.returncode == 0 else None,
        "treeSha": tree.stdout.strip() if tree.returncode == 0 else None,
        "dirty": bool(status.stdout.strip()) if status.returncode == 0 else True,
    }


def evaluate_gate(
    root: Path,
    config: dict,
    check_results: dict[str, str] | None = None,
    candidate_manifest: dict | None = None,
) -> dict:
    check_results = check_results or {}
    errors: list[str] = []
    current = git_info(root)

    # 1. Scope V2 & scientific/clinical invariants (never auto-close SCRUM-373, OCT remains DEFERRED)
    sci = config.get("scopeV2", {}).get("scientificGate", {})
    if sci.get("jira") != "SCRUM-373" or sci.get("status") != "OPEN" or sci.get("autoCloseAllowed") is not False:
        errors.append("SCRUM-373 scientific gate must remain OPEN with autoCloseAllowed=false.")

    deferred = config.get("scopeV2", {}).get("deferred", [])
    if not any("OCT" in str(item) and "DEFERRED" in str(item) for item in deferred):
        errors.append("OCT inference must remain explicitly marked DEFERRED in scopeV2.")

    # 2. Contracts & workflows
    contracts = [ccm.file_record(root / p, root) for p in config.get("requiredContracts", [])]
    workflows = [ccm.file_record(root / p, root) for p in config.get("requiredWorkflows", [])]
    missing_files = [
        item["path"]
        for item in (*contracts, *workflows)
        if not item.get("exists")
    ]

    # 3. Four-role positive/negative test coverage presence
    role_coverage: dict[str, list[dict]] = {}
    for role, paths in config.get("roleCoverage", {}).items():
        records = [ccm.file_record(root / p, root) for p in paths]
        role_coverage[role] = records
        missing_files.extend(r["path"] for r in records if not r.get("exists"))

    # 4. Invariant tests presence
    invariants = {
        key: ccm.file_record(root / path, root)
        for key, path in config.get("invariantTests", {}).items()
    }
    missing_files.extend(r["path"] for r in invariants.values() if not r.get("exists"))

    if missing_files:
        errors.append(f"Missing required contract/workflow/test files: {', '.join(sorted(set(missing_files)))}")

    # 5. Migration plan integrity
    try:
        migrations = ccm.migration_plan(root)
        missing_migrations = [m["path"] for m in migrations if not m.get("exists")]
        if missing_migrations:
            errors.append(f"Missing migration SQL files: {', '.join(missing_migrations)}")
    except ValueError as exc:
        migrations = []
        errors.append(str(exc))

    # 6. No skipped/failed required checks
    bad_checks = {
        name: status
        for name, status in check_results.items()
        if status not in ("PASS",)
    }
    if bad_checks:
        errors.append(f"Required checks not PASS (skip/fail/blocked cannot pass): {bad_checks}")
    errors.extend(candidate_errors(root, candidate_manifest, current))

    # 7. Blockers & P0/P1 defects
    blockers = config.get("blockersAndGaps", [])
    open_blockers = [
        b for b in blockers if b.get("status") not in ("MERGED", "VERIFIED")
    ]
    for b in open_blockers:
        if not b.get("owner") or not b.get("scopeReductionPlan"):
            errors.append(f"Open blocker {b.get('code')} missing owner or scopeReductionPlan.")

    open_p0_p1 = [
        d for d in config.get("defects", [])
        if d.get("severity") in ("P0", "P1") and d.get("status") != "CLOSED"
    ]

    if errors:
        entry_gate_status = "FAIL"
    elif open_blockers or open_p0_p1:
        entry_gate_status = "BLOCKED"
    else:
        entry_gate_status = "PASS"

    return {
        "gate": config.get("gate"),
        "jira": config.get("jira"),
        "evaluatedAtUtc": datetime.now(timezone.utc).isoformat(),
        "git": current,
        "entryGateStatus": entry_gate_status,
        "errors": errors,
        "openBlockers": open_blockers,
        "openP0P1Defects": open_p0_p1,
        "migrationCount": len(migrations),
        "contracts": contracts,
        "workflows": workflows,
        "roleCoverage": role_coverage,
        "invariants": invariants,
        "checks": candidate_manifest.get("checks", {}) if isinstance(candidate_manifest, dict) else check_results,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--config", type=Path, default=SCRIPT_DIR / "sprint7-entry-gate.json")
    parser.add_argument("--check", action="append", default=[], metavar="NAME=PASS|FAIL|SKIP|BLOCKED")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--candidate-manifest", type=Path, help="Manifest from create_candidate_manifest.py for this exact candidate.")
    parser.add_argument("--strict", action="store_true", help="Exit 1 unless entryGateStatus == PASS")
    args = parser.parse_args()

    root = args.root.resolve()
    config = json.loads(args.config.read_text(encoding="utf-8"))
    checks = ccm.pairs(args.check)
    candidate = None
    if args.candidate_manifest:
        try:
            candidate = json.loads(args.candidate_manifest.read_text(encoding="utf-8"))
        except (OSError, ValueError):
            pass  # Missing or malformed evidence must produce a failed gate, not an operator PASS.
    report = evaluate_gate(root, config, checks, candidate)

    rendered = json.dumps(report, indent=2, ensure_ascii=False)
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(rendered + "\n", encoding="utf-8")
    else:
        print(rendered)

    if args.strict and report["entryGateStatus"] != "PASS":
        return 1
    if report["entryGateStatus"] == "FAIL":
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
