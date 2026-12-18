# Plan: A progress board for the project and roadmap

Spec: none (tooling path)

## Context
Kieron can't see where changes and ideas stand. GitHub Milestones miss work in flight; ideas live only in private memory notes. Board 4 (https://github.com/users/stickleprojects/projects/4) exists. Step 1 result: neither GitHub App can see it (GraphQL NOT_FOUND). Apps get Projects permission only on organisations. Kieron chose a keyring token, with a script to create and manage it. Repo files stay the source of truth; the board mirrors them.

## Approach
Two tools in `tools/`, no `.sdlc/` changes and no workflow changes.

- `tools/board_token.sh`: `set` (hidden prompt, stores in the keyring with `secret-tool`, service `pc-shop-board`), `status` (present? valid? who? has project access to board 4? never prints the token), `delete`. `set` again rotates. Token: classic, scope `project` only. Never written to disk.
- `tools/board.py` (Python, stdlib; calls `gh api graphql`). The board token goes only in the environment of the GraphQL calls that touch the board. Issue work (create, label, retitle) uses the session's own App `gh`, as now.
  - `board.py check`: token, board and fields OK? `board.py setup`: creates the missing `Stage` field, idempotent.
  - `board.py sync [--write] [--create]`: prints each card's Stage; `--write` updates the board; `--create` also opens missing issues. Without flags it only reports.
  - `board.py idea "title" --body-file F`: opens an issue labelled `idea` (Stage Idea). `board.py link <issue> <slug>`: an idea becomes a change (retitles it with the slug, drops `idea`).
- Build or adopt: no library needed (a few GraphQL calls); no Plane/Kaneo (decided with Kieron: hosting cost, drift from the repo).

**Board fields (exact, O2).** Built-in Title, Assignees, Labels, Milestone, Linked pull requests, Repository are used as they are. One field to add: `Stage`, single select, options in order: Idea, Intent, Spec, Plan, Building, PR, Done. Board layout: Board, column by Stage. The built-in `Status` field is left unused. Nothing else.

**How a Stage is worked out (open question 2).**
1. A change (folder `changes/<slug>/` on `origin/main`): `make status` stage: intent→Intent, spec→Spec, plan→Plan, build→Building; `status = "done"` in `change.toml`→Done.
2. An open PR whose head branch is `intent/<slug>`, `spec/<slug>`, `plan/<slug>` or `build/<slug>` moves it to that stage; a `build/` PR is the code PR, so Stage PR. Highest wins; never goes backwards from main.
3. Tooling path: its one PR is `build/<slug>`, so it shows PR while open.
4. Ideas: an open issue with label `idea`, no change folder: Idea (the board owns this).
5. Chores (open question 3): label `chore`, no folder. Raised by whoever starts the chore. Open PR mentioning `#N`→PR; closed issue→Done; open with no PR→Building.
6. A Stage the script can't work out is left alone and printed. po-state is never read or copied to the board.

**Linking and creating (questions 4 and 5).** The issue for a change is found by its slug in the title (`0029-progress-board: A progress board…`). No change to `make new-change` or `change.toml`, so nothing goes upstream. `sync --create` opens the missing issue (milestone from the intent's `Milestone:` line, body = link to the change folder); only with `--create`. Only the final code PR says `Closes #N`.

## Steps
1. **MVP, works end to end:** `board_token.sh`, `board.py` check/setup/sync (`--write`), Stage rules 1–3, `make board` and `make board-check` targets, ruff/shellcheck lists, tests. `--create` opens the issues for the existing changes, so the milestone ends with a real board of every change. Kieron stores the token, runs `make board`, and sees it.
2. Chores (rule 5), `idea` and `link` commands, `--create` refinements, README section (*The progress board*).
3. The 11 idea notes: Claude drafts 11 short public summaries into the scratchpad; Kieron reads them; only then are they posted with `board.py idea`. Nothing private in them.

Files: `tools/board_token.sh`, `tools/board.py`, `tools/tests/board_test.py`, `tools/tests/board_token_test.sh`, `Makefile` (targets, lint lists, `test-tools`), `README.md`.

## Verification
- **Definition of done:** Any code, Command or CLI
- Tests (offline: fake `gh` and fake `secret-tool` on PATH): `python3 tools/tests/board_test.py` and `tools/tests/board_token_test.sh`, run through `make test-tools`. Checks: each Stage rule (outcome O4); `--write` sends one update per changed card and none when equal; a Stage it can't place is reported and left alone; the token is never printed and never written to a file; `set` stores nothing when the check fails.
- Lint: `shellcheck tools/*.sh tools/tests/*.sh` and `ruff check tools/board.py tools/tests/board_test.py`.
- Outcomes: O1 one issue per change (test: `--create` opens one per change without an issue, none for ones that have one, bugs included, chores by label); O2 the field list above (test: `setup` creates exactly Stage and its seven options, and is idempotent); O3 ideas are issues (test: `idea` opens a labelled issue; `link` retitles it); O4 sync as above; O5 no intent/spec/plan PR says `Closes` (the PR body of this change does it once); O6/O7 no workflow files in the diff (`git diff --stat main -- .github` is empty).
- By hand once, against the real board: `tools/board_token.sh status`, `make board`, `make board WRITE=1`, open board 4.

## Risks
- A classic token with `project` scope covers all of Kieron's projects. It lives only in the keyring; revoke it by `board_token.sh delete` and on GitHub.
- GitHub could add user-board permissions for Apps later; then the token step is dropped and nothing else changes.
- No ADR covers it; no ADR trigger met: Architecture decision needed: none (no ADR).

## Descopes
- Human check: store the real token and run `make board WRITE=1` against board 4, then look at the board, because no offline test can reach the live board. Approved: Kieron, 2026-12-18.
- Descope: the live GraphQL calls are tested only through fakes in CI, because CI has no token. Approved: Kieron, 2026-12-18.
