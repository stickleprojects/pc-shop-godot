# Adjustment 0019: Core tests on documents-only PRs join M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0023-check-docs](../../../changes/0023-check-docs/)

## What changes

M3 (Inside the machine) takes 0023-check-docs, process tooling: a PR that changes only documents also runs the core tests, because some of them check the README and files in `docs/`. M3's goal and exit criteria don't change.

## Why

The review of 0022-check-pr led to the gap being found on 17 Dec 2026, and Kieron asked for this follow-up the same day.
