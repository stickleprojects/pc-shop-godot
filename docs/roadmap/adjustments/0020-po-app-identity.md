# Adjustment 0020: The PO agent's own GitHub App joins M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0024-po-app-identity](../../../changes/0024-po-app-identity/)

## What changes

M3 (Inside the machine) takes 0024-po-app-identity, process tooling: the PO agent gets its own GitHub App, so its PR opinions and requested changes show under their own bot name and not under the App that writes the code. M3's goal and exit criteria don't change.

## Why

Kieron asked for a PO agent on 17 Dec 2026, running beside him on PRs, and asked whether it could have an App of its own. It sits in M3 only because the validator needs every change on a milestone, as the earlier tooling changes did.
