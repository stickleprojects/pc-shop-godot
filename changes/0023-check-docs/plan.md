# Plan: Run the core tests on PRs that change only documents

<!-- Stage 3 (Build). Produced against intent.md, approved by the engineer before any code is written. -->

Spec: none (tooling path)
Approved: Kieron, 2026-12-17 (in the session)

## Approach

A new make target, `check-docs`, runs `validate` and `test-core`. The pipeline's `pr-check-target.sh` runs it on a documents-only PR once the repo variable `SDLC_PR_DOCS_TARGET` names it.

`test-core` rather than `coverage`: a document can't change the coverage figures.

Build or adopt: nothing to adopt; it is one line in the `Makefile`.

## Steps

1. Add the case to `tools/tests/pr_check_test.sh` and the target to the `Makefile`.
2. Update the README's *What CI runs* table and `CLAUDE.md`.
3. After the merge, Kieron sets `SDLC_PR_DOCS_TARGET=check-docs`.

## Verification

- **Definition of done:** Any code, Command or CLI, Docs only.

| Outcome | Test | Expected |
|---|---|---|
| O1 | `pr_check_test.sh`, case `check_docs_runs_validate_and_the_core_tests`, run by `make test-tools`: what `make -n check-docs` would run | validate and the core suite, and no Godot tests |
| O2 | On the laptop: remove a part's name from `docs/model-data.md`, run `make check-docs`, put it back and run it again | fails naming the document, then passes |
| O3 | The time of `make check-docs` on the laptop, and the first documents-only PR in CI | about 10 s more than `make validate` |

Before the PR: the test above, shellcheck and `make validate`. This PR changes the `Makefile` and `tools/`, so CI runs the full check on it once.

## Risks

- A Godot test that reads a document under `docs/` would still be missed. None does today: they read only files under `assets/`, which get the full check.
- No ADR trigger is met.

## Descopes

None.
