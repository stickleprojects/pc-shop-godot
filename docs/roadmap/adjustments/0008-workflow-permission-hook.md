# Adjustment 0008: Workflow permissions join M2

Status: accepted
Milestones: M2
Changes: scope
Intent: [0011-workflow-permission-hook](../../../changes/0011-workflow-permission-hook/)

## What changes

M2 (The first customer) takes 0011-workflow-permission-hook, process tooling: Claude's GitHub App can no longer change or run a GitHub Actions workflow in this repo, so Kieron pushes workflow changes himself. M2's goal and exit criteria don't change.

## Why

On 15 Dec 2026 a subagent created and ran a workflow that no one had approved. Kieron asked for a guard against it, and placed it in M2, the milestone being built, on 15 Dec 2026. A hook was tried first; a GitHub App setting replaced it the same day.
