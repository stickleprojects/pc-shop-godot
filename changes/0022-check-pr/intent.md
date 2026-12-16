# Intent: Skip the game tests on PRs that only change workflow or pipeline files

Originator: Kieron
Product owner: Kieron
Milestone: M3
Adjustment: 0018-check-pr
Kind: tooling

## Problem

A PR that changes one line of a workflow file runs every test. On 17 Dec 2026, PR #105 changed four lines of `audio.yml` and waited 13 minutes for `check`, 9 of them on the Godot and frame tests, which can't find a fault in that file.

CI has two settings for a PR: one that changes only documents runs `make validate`, and any other runs all of `make check`.

## Proposed outcome

- **O1. A workflow or pipeline PR runs only the checks that can fail on it.** When every changed file is a workflow file, a pipeline file (`.sdlc/`, `.claude/`) or a document, `make check-pr` runs lint, the tooling tests, the core tests, validate and exec-bits. It skips the Godot, frame and audio tests.
- **O2. Every other PR runs the full `make check`,** as now: one with any other file, such as game code, tests, models, data, `Makefile`, `tools/` or `.github/actions/`.
- **O3. When it can't tell what changed, it runs the full check.** That includes a run outside a PR, such as on the laptop.
- **O4. The log says which it chose, and why.**
- **O5. A failing check still fails the PR,** on both paths.

## Affected users and systems

- The CI `check` job on PRs, once Kieron sets the repo variable `SDLC_PR_CHECK_TARGET=check-pr`. Until then nothing changes.
- Main is unaffected: a merge that isn't documents-only still gets the full check afterwards.
- No game code.

## Constraints

- **No workflow file changes.** The pipeline already lets a project name its PR target.
- **Tooling path:** the code stays inside `tools/` and `Makefile`.
- **A document-only PR still runs `make validate`,** which the pipeline decides before `check-pr` runs.

## Open questions

None.
