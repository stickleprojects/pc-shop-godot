# Adjustment 0024: A progress board joins M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0029-progress-board](../../../changes/0029-progress-board/)

## What changes

M3 (Inside the machine) takes 0029-progress-board, process tooling: a GitHub Projects board with a Stage for every change, bug and idea, kept in step with the repo by a small sync script. M3's goal and exit criteria don't change.

## Why

Kieron asked on 17 Dec 2026 for a kanban view of the project and roadmap without Jira. GitHub Milestones count only PRs, so work in flight does not show. It sits in M3 only because the validator needs every change on a milestone, as the earlier tooling changes did.
