# Adjustment 0002: CI tooling for the AWS runners joins M1

Status: accepted
Milestones: M1
Changes: scope
Intent: [0002-aws-runner-tooling](../../../changes/0002-aws-runner-tooling/)

## What changes

M1 (The bench and the cover) takes a second change, 0002-aws-runner-tooling, as finishing work. It's CI tooling, not game scope: a pinned Godot version file, and a CI setup step that uses tools preinstalled on the AWS build runners. M1's goal and exit criteria don't change. Adjustment 0001 said M1 would be delivered by one change; this record updates that point.

## Why

On 14 Dec 2026 Kieron decided to run pc-shop-godot's CI `check` on the stickleprojects AWS build runners (aws-build-runner PR #172). He chose to place the tooling it needs under M1, as finishing work for the CI that M1 built.
