# Adjustment 0003: CI caching joins M1

Status: accepted
Milestones: M1
Changes: scope
Intent: [0004-ci-cache](../../../changes/0004-ci-cache/)

## What changes

M1 (The bench and the cover) takes another CI tooling change as finishing work: 0004-ci-cache caches the Godot download and NuGet packages in CI. M1's goal and exit criteria don't change.

## Why

After choosing to stay on GitHub-hosted runners on 14 Dec 2026 (aws-build-runner PR #174), Kieron asked for this follow-up to 0002-aws-runner-tooling and placed it with that change, under M1.
