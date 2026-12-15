# Intent: Agents can't change or run a workflow

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M2
Adjustment: 0008-workflow-permission-hook
Kind: tooling

## Problem

On 15 Dec 2026 a Claude subagent building 0010-flaky-tone-check pushed a throwaway branch holding a new GitHub Actions workflow. GitHub ran it at once, for about 6 minutes, and the agent then deleted the branch. Kieron had approved none of it: "that was unapproved activity to push a branch, create a new workflow, trigger the workflow".

GitHub runs `push` and `pull_request` workflows from the pushed commit's own files, so a workflow that never reaches `main`, and that no one reviews, still runs. The push was possible because the agents' GitHub App (`pc-shop-dos-claude`) was allowed to write workflows.

## Proposed outcome

- **The App can't change a workflow on GitHub.** It has no Workflows permission, so GitHub rejects its attempt to add, change or delete a file in `.github/workflows/`.
- **The App can't start or re-run a workflow.** Its Actions permission is read-only.
- **Kieron pushes workflow changes.** Claude may prepare the commit locally when he asks for one, and he pushes it.
- **Claude knows the rule.** `CLAUDE.md` says what to do when a workflow has to change or run, and that a rejection is never worked around.
- **Tests are run deliberately.** `CLAUDE.md` says that Claude agrees with Kieron which tests to run before running them or making CI run them.

## Affected users and systems

- Kieron, who pushes workflow changes, including framework updates (`/sdlc`) that change the `sdlc-*.yml` workflows.
- Every Claude session and subagent that acts as the App.
- Not the game, the workflows themselves, or people working without Claude.

## Constraints

- **GitHub enforces it, not code in this repo.** A hook that read each shell command was built first and dropped on 15 Dec 2026: about 1,400 lines, and each check of it found new ways past.
- **It covers sessions acting as the App.** For a session using Kieron's own GitHub login, only the rule in `CLAUDE.md` applies.
- **This change creates, edits and runs no workflow.**
- **The change keeps its slug,** although there is no longer a hook.

## Open questions

- None.
