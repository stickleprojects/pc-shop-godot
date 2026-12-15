# Plan: Agents can't change or run a workflow

<!-- Stage 3 (Build). Produced against intent.md, approved by the engineer before it merges. -->

Spec: none (tooling path)
Approved: Kieron, 2026-12-15

## Context

The first plan was a PreToolUse hook that read every shell command. It was dropped on 15 Dec 2026 for a GitHub setting that does the same job at the push. Intent: `changes/0011-workflow-permission-hook/intent.md`.

## Approach

GitHub enforces the rule through the App's permissions, and `CLAUDE.md` and the README explain it. No code, hook or workflow is added.

## Steps

1. Kieron sets the App's Workflows permission to "No access". Done 15 Dec 2026.
2. `CLAUDE.md`: the workflow rule, and the *Running tests* section.
3. `README.md`: *Workflow permissions*, for how a workflow change gets to GitHub.
4. Test whether the App can still push a branch that merged a workflow change from `main`, and write the answer in the README.

## Verification

- **Definition of done:** Docs only.
- **The permission:** `gh api /apps/pc-shop-dos-claude --jq .permissions`, run as the App, shows no `workflows` key and `"actions":"read"`. Checked 15 Dec 2026.
- **Merging main:** on a scratch branch with no PR, push a commit older than the last workflow change on `main`, merge `main` and push again. Record whether GitHub accepts it, then delete the branch. A branch push without a PR starts no workflow here. Result, 15 Dec 2026: accepted, with a token issued after the permission was removed, and no workflow ran.

## Descopes

- Descope: no test that GitHub rejects a real workflow change from the App, because if the setting were wrong the test itself would run an unapproved workflow. Approved: Kieron, 2026-12-15.

## Risks

- A token issued before the permission changed may keep the old permission until it expires, within an hour.
- The App may not be able to merge a PR that changes a workflow, so Kieron merges those by hand.
- Architecture decision needed: none.
