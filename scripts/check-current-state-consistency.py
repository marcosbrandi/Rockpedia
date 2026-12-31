#!/usr/bin/env python3
"""Fail when the current-state surfaces diverge.

docs/project-status.md is the single current-state entry point. This check
keeps it, the README, the roadmap and PROJECT_MEMORY.md in agreement on the
dated snapshot baseline (a snapshot observation, never a claim about the
live master tip) and on every phase/overall percentage, requires volatile
PR/issue/branch inventory to be labeled a dated observation, requires the
README to link
the status document first, and requires every audit document to carry the
closed-snapshot seal. Standard library only; run from the repository root:

    python3 scripts/check-current-state-consistency.py
"""

import os
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
errors = []


def read(rel):
    path = ROOT / rel
    if not path.exists():
        errors.append(f"missing file: {rel}")
        return ""
    return path.read_text(encoding="utf-8")


def check(label, condition, detail=""):
    if not condition:
        errors.append(f"{label}{': ' + detail if detail else ''}")


readme = read("README.md")
status = read("docs/project-status.md")
roadmap = read("docs/project-roadmap.md")
memory = read("PROJECT_MEMORY.md")
# Only the current section of the memory is a current-state surface; the
# rest is dated history and must not be held to current values.
memory_current = memory.split("## Historical repository status")[0]

# --- README links the status document first -------------------------------
first_link = re.search(r"\]\((docs/[^)]+)\)", readme)
check(
    "README first docs link is the current-state entry point",
    bool(first_link) and first_link.group(1) == "docs/project-status.md",
    f"found {first_link.group(1) if first_link else 'none'}",
)

# --- Documented baseline agrees everywhere --------------------------------
def baseline(label, text, pattern):
    match = re.search(pattern, text)
    check(f"{label} declares a documented baseline", bool(match))
    return match.group(1) if match else None


baselines = {
    "README": baseline("README", readme, r"Documented baseline: `master` at `([0-9a-f]+)`"),
    "status": baseline("status", status, r"Current snapshot[^\n]*\(master `([0-9a-f]+)`\)"),
    "roadmap": baseline("roadmap", roadmap, r"canonical `master` at `([0-9a-f]+)`"),
    "PROJECT_MEMORY": baseline(
        "PROJECT_MEMORY", memory_current,
        r"Documented baseline: `master` at `([0-9a-f]+)`"),
    "PROJECT_MEMORY heading": baseline(
        "PROJECT_MEMORY heading", memory_current,
        r"Current repository status[^\n]*\(master `([0-9a-f]+)`\)"),
}
check(
    "documented baseline agrees across README/status/roadmap/PROJECT_MEMORY",
    len({value for value in baselines.values() if value}) == 1,
    str(baselines),
)

# --- Documented baseline is real, ancestral and not stale -----------------
# A baseline that merely agrees across documents can still lag behind master
# (this happened after PR #189: documents said 31bf8e8, master was b8be1d0,
# and the check passed). Require the baseline to resolve to a real commit
# that is an ancestor of HEAD; on pull requests require it to equal the base
# master tip (first parent of the PR merge commit), so a stale baseline
# fails CI and must be refreshed in the same PR. Full history is required:
# the workflow checks out with fetch-depth: 0.
def git(*args):
    return subprocess.run(
        ["git", *args], cwd=ROOT, capture_output=True, text=True
    )


baseline_value = next((value for value in baselines.values() if value), None)
if baseline_value:
    resolved = git("rev-parse", "--verify", f"{baseline_value}^{{commit}}")
    check(
        "documented baseline resolves to a real commit",
        resolved.returncode == 0,
        baseline_value,
    )
    if resolved.returncode == 0:
        full = resolved.stdout.strip()
        ancestor = git("merge-base", "--is-ancestor", full, "HEAD")
        check(
            "documented baseline is an ancestor of HEAD",
            ancestor.returncode == 0,
            f"{baseline_value} is not an ancestor of HEAD "
            "(stale, divergent or shallow history; fetch full history)",
        )
        if os.environ.get("GITHUB_EVENT_NAME") == "pull_request":
            base_tip = git("rev-parse", "--verify", "HEAD^1^{commit}")
            check(
                "documented baseline equals the pull-request base master tip",
                base_tip.returncode == 0 and base_tip.stdout.strip() == full,
                f"baseline {baseline_value}, base tip "
                f"{base_tip.stdout.strip()[:7] if base_tip.returncode == 0 else 'unresolved'}; "
                "refresh the documented baseline in this PR",
            )
check(
    "status explains the baseline semantics",
    "real ancestor of `HEAD`" in status and "base `master` tip" in status,
)

# --- Dated snapshot semantics on every surface ----------------------------
# The baseline records the master commit observed on the snapshot date,
# before the change carrying the note; it therefore lags the live tip by
# at least that change's merge commit. No surface may present it as the
# current tip, and every surface must carry the same snapshot date.
snapshot_dates = {}
for label, text in (("README", readme), ("status", status),
                    ("roadmap", roadmap), ("PROJECT_MEMORY", memory_current)):
    match = re.search(r"Snapshot date: (\d{4}-\d{2}-\d{2})", text)
    check(f"{label} declares a snapshot date", bool(match))
    if match:
        snapshot_dates[label] = match.group(1)
    check(
        f"{label} states dated-snapshot baseline semantics",
        "dated snapshot baseline, not the current `master` tip" in text
        and "never treat this baseline as the current tip" in text,
    )
check(
    "snapshot date agrees across README/status/roadmap/PROJECT_MEMORY",
    len(set(snapshot_dates.values())) == 1,
    str(snapshot_dates),
)

# --- Percentages agree everywhere -----------------------------------------
# Each value is (numerator, denominator, percent) with percent recomputed.
def value(num, den, pct):
    return (float(num), int(den), float(pct))


def readme_values():
    section = readme.split("## Project progress overview", 1)[1].split("\n## ", 1)[0]
    rows = re.findall(r"([\d.]+)% \(([\d.]+) / (\d+)\)", section)
    return [value(num, den, pct) for pct, num, den in rows]


def roadmap_values():
    section = roadmap.split("## 1. Executive summary", 1)[1].split("\n## ", 1)[0]
    rows = re.findall(r"\| (?:\*\*)?([\d.]+) / (\d+)(?:\*\*)? \| \*\*([\d.]+)%\*\* \|", section)
    return [value(num, den, pct) for num, den, pct in rows]


def status_values():
    current = status.split("## Historical inventory")[0]
    phases = re.findall(r"Phase \d+ ([\d.]+)/(\d+) = ([\d.]+)%", current)
    overall = re.search(r"Overall: (\d+)/(\d+) = ([\d.]+)%", current)
    values = [value(num, den, pct) for num, den, pct in phases]
    if overall:
        values.append(value(*overall.groups()))
    return values


def memory_values():
    phases = re.findall(
        r"Phase \d+ ([\d.]+)% \(([\d.]+)/(\d+)\)", memory_current)
    overall = re.search(r"Overall (\d+)/(\d+) = ([\d.]+)%", memory_current)
    values = [value(num, den, pct) for pct, num, den in phases]
    if overall:
        values.append(value(*overall.groups()))
    return values


surfaces = {"README": readme_values(), "roadmap": roadmap_values(),
            "status": status_values(), "PROJECT_MEMORY": memory_values()}
for label, values in surfaces.items():
    check(f"{label} lists 10 phases plus overall", len(values) == 11, f"found {len(values)}")
    for num, den, pct in values:
        check(
            f"{label} percentage arithmetic {num}/{den}",
            abs(round(100 * num / den, 1) - pct) < 0.05,
            f"declared {pct}%",
        )
check(
    "phase/overall percentages agree across README/roadmap/status/PROJECT_MEMORY",
    surfaces["README"] == surfaces["roadmap"] == surfaces["status"]
    == surfaces["PROJECT_MEMORY"],
    "; ".join(f"{label}={values}" for label, values in surfaces.items()),
)

# --- Audit state and priority are stated in the entry point ---------------
current_status = status.split("## Historical inventory")[0]
check("status declares the audit closed", "Audit: closed" in current_status)
check("README declares the audit closed", "Audit: **closed**" in readme)
check("roadmap declares the audit closed", "Audit: closed" in roadmap)
check(
    "roadmap documentation/governance workstream is not In progress",
    "**Status: In progress — tracked by [Issue #149]" not in roadmap
    and "**Status: Closed — audit closed" in roadmap,
)
check(
    "status references Issue #149 as historical, not in progress",
    "#149 (historical audit tracker" in current_status
    and "not an audit in progress" in current_status,
)
check("status references Issue #180", "#180" in current_status)
for label, text in (("README", readme), ("status", current_status), ("roadmap", roadmap)):
    check(
        f"{label} carries no stale pending-integration wording",
        "pending PR/CI/merge" not in text and "added locally" not in text,
    )
check(
    "status declares the owner UI-skeleton priority",
    "UI skeleton with design/layout first" in current_status,
)
check("PROJECT_MEMORY declares the audit closed",
      "Audit: closed" in memory_current)
check(
    "PROJECT_MEMORY declares the owner UI-skeleton priority",
    "UI skeleton with design/layout first" in memory_current,
)
check(
    "PROJECT_MEMORY points at the single current-state entry point",
    "single current-state entry point" in memory_current,
)

# --- Volatile inventory is a dated observation, never current state -------
# Open PRs/issues and remote branches change without any commit to this
# repository, so no document can keep them current. They may only appear
# labeled as a dated observation that must be re-checked live.
for label, text in (("status", current_status),
                    ("PROJECT_MEMORY", memory_current)):
    check(
        f"{label} labels volatile inventory as a dated observation",
        text.count("Volatile inventory — dated observation") >= 2
        and "not current state; re-check live" in text,
    )
    for stale in ("Open PRs observed", "Open issues observed",
                  "Remote branches observed"):
        check(
            f"{label} has no unlabeled volatile inventory ({stale})",
            stale not in text,
        )

# --- Historical audit documents stay sealed -------------------------------
for path in sorted((ROOT / "docs" / "audit").glob("*.md")):
    text = path.read_text(encoding="utf-8")
    check(
        f"{path.relative_to(ROOT)} carries the closed-snapshot seal",
        "sealed-closed-snapshot" in text and "audit closed 2026-12-31" in text,
    )
check(
    "status historical section carries the closed-snapshot seal",
    "sealed-closed-snapshot" in status,
)

if errors:
    print("Current-state consistency check FAILED:")
    for error in errors:
        print(f"- {error}")
    sys.exit(1)

print(
    "Current-state consistency check passed: baseline "
    f"{next(iter(baselines.values()))}, overall "
    f"{surfaces['status'][-1][0]:g}/{surfaces['status'][-1][1]} = "
    f"{surfaces['status'][-1][2]}% agree across README, roadmap, status "
    "and PROJECT_MEMORY; dated snapshot semantics and volatile-inventory "
    "labels present; audit snapshots sealed."
)
