# Plan: Skip the game tests on PRs that only change workflow or pipeline files

<!-- Stage 3 (Build). Produced against intent.md, approved by the engineer before any code is written. -->

Spec: none (tooling path)
Approved: Kieron, 2026-12-17 (in the session, from the table of what runs and what is skipped)

## Approach

A new script, `tools/pr_check.sh`, lists the files a PR changes and prints the make targets to run. `make check-pr` runs them. The pipeline's `pr-check-target.sh` runs that target once the repo variable `SDLC_PR_CHECK_TARGET` names it.

- **What changed:** on a `pull_request` run, CI checks out GitHub's merge of the PR, so the changes are `HEAD^1..HEAD`, as in the pipeline's own script. Renames are listed as both paths, so moving game code into `.claude/` still counts as game code.
- **Light files:** `.github/workflows/*`, `.sdlc/*`, `.claude/*`, `docs/*`, `changes/*` and top-level `*.md`. Any other path means the full check, so a new folder is covered by the full check until someone adds it here.
- **Not light:** `.github/actions/` (it installs Godot and the packages the tests need), `.sdlc-local/`, `Makefile` and `tools/`.
- **The core tests stay in the light set:** they take about 9 s in CI, and some of them check the README and files in `docs/`. No Godot, frame or audio test reads a light file.
- **In doubt, the full check:** not a `pull_request` run, `HEAD` is not a merge, git fails, or nothing changed.

Build or adopt: `paths` filters in the workflow would need a workflow change, and a required check that is filtered out never reports.

## Steps

1. Add `tools/tests/pr_check_test.sh`, with its line in `tools/tests/run.sh`, then `tools/pr_check.sh` and the `check-pr` target in the `Makefile`.
2. Document it in the README and `CLAUDE.md`.
3. After the merge, Kieron sets `SDLC_PR_CHECK_TARGET=check-pr`.

## Verification

- **Definition of done:** Any code, Command or CLI, Docs only.

`tools/tests/pr_check_test.sh` builds small git repos with real merge commits and runs the script in them. `make test-tools` runs it.

| Outcome | Test | Expected |
|---|---|---|
| O1 | A workflow file; a `.sdlc/` and a `.claude/` file; a workflow file with documents | prints `lint test-tools coverage validate exec-bits` |
| O2 | One case for each: `src/`, `tests/`, `assets/`, `data/`, `Makefile`, `tools/`, `.github/actions/`, `.sdlc-local/`, a nested `.md`, a workflow file together with game code, game code moved into `.claude/` (its old path counts) | prints `check` |
| O3 | Not a `pull_request` run; `HEAD` not a merge; nothing changed; outside a git repo | prints `check` |
| O4 | Every case | stderr says what runs, and names the file or the reason |
| O5 | `make check-pr` with a stub script and a target that fails, and with a script that fails | non-zero exit |
| Real targets | Every target the script prints is in the `Makefile` | pass |

Before the PR: `tools/tests/pr_check_test.sh`, shellcheck, `make validate` and `make exec-bits`. The rest of `make check` is not run on the laptop, because nothing it reads changes. This PR changes the `Makefile` and `tools/`, so CI runs the full check on it once.

## Risks

- **A workflow change could break how CI runs the game tests,** for example by changing the .NET version in `sdlc-ci.yml`, and the PR wouldn't show it. The full run on main after the merge does. Kieron accepted this in the session.
- **0021 also edits the `Makefile`.** This change adds one target and merges before that build starts.
- No ADR trigger is met.

## Descopes

None.
