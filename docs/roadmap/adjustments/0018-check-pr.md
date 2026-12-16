# Adjustment 0018: Lighter checks on workflow PRs join M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0022-check-pr](../../../changes/0022-check-pr/)

## What changes

M3 (Inside the machine) takes 0022-check-pr, process tooling: a PR that changes only workflow or pipeline files skips the core, Godot, frame and audio tests. M3's goal and exit criteria don't change.

## Why

On 17 Dec 2026, a four-line workflow change (PR #105) waited 13 minutes for tests that couldn't find a fault in it. Kieron asked for this the same day, beside 0021-test-speed.
