# Intent: A progress board for the project and roadmap

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M3
Adjustment: 0024-progress-board
Kind: tooling

## Problem

Kieron cannot see, at a glance, where the project and its roadmap stand, and does not want to run Jira for it. GitHub Milestones count only merged and open PRs, so work in flight does not show: M3 looked finished while 0026 and 0027 were still building. Ideas are worse off: they live only in Claude's private memory notes on one laptop (11 `idea-*.md` files), where nobody can see, rank or comment on them. An earlier objection (14 Dec 2026) to a second roadmap still stands: anything new must not drift from the repo.

## Proposed outcome

A GitHub Projects board shows every change, bug and idea as a card in a kanban, so that "where are we?" is answered by opening one page.

Agreed with Kieron on 17 and 18 Dec 2026:

- **O1. One issue per change.** Each change (feature, tooling or bug) has one GitHub issue, carrying the change's milestone and its slug in the title. Bugs (`changes/*/bug.md`) are included. Chores have no change folder, so each chore gets an issue raised to cover it (Kieron, 18 Dec 2026, correcting the first draft); its Stage comes from that issue's PRs (open: PR; merged: Done) and not from `changes/`.
- **O2. A Stage field on the board:** Idea, Intent, Spec, Plan, Building, PR, Done. Kieron creates the board himself and owns it; the sync script only updates it. This intent decides the fields; the plan lists them exactly.
- **O3. Ideas are issues.** An idea is a GitHub issue labelled `idea`, at Stage Idea, and so public like the repo. Capturing one takes seconds and needs no PR. When an idea becomes a change, `make new-change` can link to its issue and reuse it, so a change keeps one issue from idea to done. The 11 existing memory notes are entered as issues once, by hand or script. (Rejected: a `docs/ideas.md` file, because every new idea would need a PR.)
- **O4. A light sync script** in `tools/` sets each issue's Stage from the repo: the folder `changes/*/` (which of intent or bug, spec, plan and build exist, and their status), open PRs, and the PO's state. The PO runs it at each event. Repo files stay the source of truth, the board only mirrors them, and a stage the script cannot work out is left alone and reported. Idea issues are the one thing the board owns.
- **O5. Only the final code PR closes a change's issue** ("Closes #N"). Intent, spec and plan PRs only mention it.
- **O6. No draft PRs at the start of work** (CI runs on draft pushes), and no GitHub workflow changes: only Kieron changes workflows. Anything that needs one is handed to him.
- **O7. Order of work:** the intent now; plan and build wait until 0026 has merged.

## Affected users and systems

- Kieron: gets the board and creates it (a few clicks); sees ideas, changes and bugs in one place.
- The PO and the Claude sessions: run the sync script at events; open issues for ideas.
- `tools/` (the script and its tests), the `Makefile`, and `make new-change` if it is to link an idea issue (that part may live in `.sdlc/` and would then be raised upstream in claude-sdlc).
- GitHub: issues, labels, the repo's Projects board.

## Constraints

- **Built in project overrides**: `tools/`, `.sdlc-local/hooks/`, `Makefile` (the `Tooling paths:` line). Anything that can only be done in `.sdlc/` is raised upstream and does not hold up the rest.
- **No workflow file changes** by Claude.
- **Not game work**: it changes nothing in the game. It sits in M3 only because the validator needs a milestone (adjustment 0024); M3's goal and exit criteria do not change.
- Ideas, and the board, are public. Nothing private goes in an idea issue.
- Needs a token that can edit the board. The script must not write secrets to disk.
- Plan and build wait for 0026 to merge.

## Open questions

- **Can a GitHub App edit a Projects board owned by a personal account (`stickleprojects`)?** Unverified. GitHub's docs say an installation token works for the Projects API in general, but the only documented App route is an organisation's "Organization projects" permission; user-owned boards are documented with a classic token with the `project` scope. The first step of the plan is to test it. If it fails, the fallback is a token Kieron supplies (kept in the keyring), or the board moves to an organisation.
- Exactly how each Stage is worked out from the repo (for example, Building is a `build.md` with open milestones or a `build/<slug>` branch; PR is an open code PR). The plan decides, and the script reports what it could not place.
- How is a chore's issue raised and told apart from a change's: a `chore` label, and who opens it (the session starting the chore)? The plan decides.
- Does `make new-change` take an optional issue number, or does the script link an idea issue to a change afterwards by slug?
- Who makes the issue for a change that has none: the script, on its first run, or `make new-change`?
- Does this need a spec? As tooling inside `Tooling paths:` it could use one PR for intent, plan and code (`Kind: tooling`); the PO can say if this one should have a spec.
