# Intent: Run the core tests on PRs that change only documents

Originator: Kieron
Product owner: Kieron
Milestone: M3
Adjustment: 0019-check-docs
Kind: tooling

## Problem

Some core tests check documents: `DocumentedPartsTests` reads `README.md` and `docs/model-data.md`, and `ShopDataTests` reads `docs/shop-data.md`. A PR that changes only documents runs `make validate` and nothing else, and so does main after the merge. If such a PR breaks one of those tests, nobody finds out until the next code PR fails. The review of PR #107 (0022-check-pr) led to this being found.

## Proposed outcome

- **O1. A documents-only PR runs `make validate` and the core tests.** `make check-docs` does both.
- **O2. A document that breaks a core test fails its PR.**
- **O3. It stays quick:** about 10 seconds more than today in CI.

## Affected users and systems

- The CI `check` job on documents-only PRs, once Kieron sets the repo variable `SDLC_PR_DOCS_TARGET=check-docs`. Until then nothing changes.
- Main still runs `make validate` after a documents-only merge, because the PR has already run the core tests.
- No game code.

## Constraints

- **No workflow file changes.** The pipeline already lets a project name its documents target.
- **Tooling path:** the code stays inside `tools/` and `Makefile`.

## Open questions

None.
