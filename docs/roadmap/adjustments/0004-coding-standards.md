# Adjustment 0004: Coding standards join M1

Status: accepted
Milestones: M1
Changes: scope
Intent: [0005-coding-standards](../../../changes/0005-coding-standards/)

## What changes

M1 (The bench and the cover) takes coding standards as finishing work: 0005-coding-standards adds analyzers, shared helpers, a short Conventions section in `CLAUDE.md` and project review rules, and brings the existing code in `src/` and `tests/` up to them. M1's goal and exit criteria don't change.

## Why

A test wait loop with a magic number and a silent timeout passed the Claude review on PR #15, because the project has no coding standards for the review to apply. Kieron placed this change in M1 on 14 Dec 2026, so the standards are in place before M2 adds more code.
