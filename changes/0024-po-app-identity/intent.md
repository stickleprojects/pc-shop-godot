# Intent: Give the PO agent its own GitHub App

Originator: Kieron
Product owner: Kieron
Milestone: M3
Adjustment: 0020-po-app-identity
Kind: tooling

## Problem

The PO agent (`~/.claude/agents/po.md`) reads pull requests against the ADRs and Kieron's recorded decisions, posts an opinion and recommendation on intent, bug, spec and plan PRs, and may request changes. It runs next to Kieron, who still approves every PR himself.

Today it acts through the one Claude App (`agent`), the same identity that writes the code. So:

- its comments and request-changes reviews look like the developer sessions' own, and Kieron cannot tell them apart at a glance;
- the identity that wrote a PR would also be the one reviewing it, which the pipeline's rule against self-review is meant to prevent;
- if Kieron later lets the PO approve spec and plan PRs, that power would belong to the same App that commits and pushes code, and could not be limited on its own.

## Proposed outcome

- **O1. The PO has its own GitHub App**, a second identity (`po`) beside `agent`, shown as `<repo>-po[bot]`. Its PR comments and reviews appear under that name.
- **O2. Narrow permissions.** The App can read the repo and PRs, and comment and review on PRs. It cannot push code, change workflows or merge. Approving stays off, enforced by what the App is allowed to do and by the production-gate hook, until Kieron says otherwise in words (a later, separate switch).
- **O3. The PO uses it per command.** The PO agent runs its `gh` calls through a small wrapper that fetches the `po` token for that call only. The session's own identity is untouched, so a developer session and the PO can run side by side without switching.
- **O4. A PO request-changes never strands a PR.** The PO can withdraw or dismiss its own review once the fixes are in, and a PR blocked by it can be unblocked by Kieron.
- **O5. No agent loops.** A PO comment or review does not start the Claude review, the spec workflow or anything else that makes more bot activity.
- **O6. Nothing is created without Kieron.** Creating the App on GitHub (the manifest flow's click and the install) happens only when Kieron says go.

## Affected users and systems

- Kieron: sees the PO's opinions under their own bot name, and does the one-off clicks to create and install the App.
- The PO agent and the Claude sessions that run it.
- The wrapper and its tests, under `tools/`; hook rules under `.sdlc-local/hooks/`.
- The repo's branch rules for team mode: whether a request-changes from a second App blocks merging, and who may dismiss it.
- `.sdlc/scripts/agent-identity.sh` already accepts an identity name (`SDLC_AGENT_IDENTITY_NAME`, `--identity`), so a second App can sit beside `agent`. `.sdlc/docs/agent-identity.md` says choosing which sessions use it is new work, and that per-persona Apps were tried in claude-sdlc #61 and taken out to keep a single identity. This change is that new work, for one persona only.

## Constraints

- **Built here, in project overrides.** The framework's `.sdlc/` is synced from claude-sdlc and is never edited; this change stays in `Tooling paths` (`tools/`, `.sdlc-local/hooks/`, `Makefile`). If the plan finds something that can only be done in `.sdlc/`, that part is raised upstream in claude-sdlc as a request, and does not hold up the rest.
- **No workflow file changes** by Claude: only Kieron changes or runs workflows (README, *Workflow permissions*). Anything that needs one is handed to him.
- **Not game work.** It is pipeline tooling and changes nothing in the game, as with 0002, 0011, 0022 and 0023. It sits in M3 only because the validator needs a milestone, as those did (adjustment 0020); M3's goal and exit criteria don't change.
- The App's private key stays in the keyring, as for `agent`; nothing long-lived is written to disk.
- The agent file lives outside the repo (`~/.claude/agents/po.md`). How the repo and the agent file stay in step is not part of this change.

## Open questions

- Does a request-changes review from a second App block merging under the repo's branch rules, and can the App dismiss its own review? To check in planning against the live rules. If it can block and cannot dismiss, the PO falls back to comments only.
- Which permissions exactly does the PO App need to read PRs, comment and review, and nothing more? To confirm against GitHub's list when the manifest is written.
- Should the production-gate hook treat the `po` identity as "never approve, never merge" by name, or rely on the App's permissions alone?
- Where does the wrapper fetch the token from: `agent-identity.sh token --identity po`, or a thin script of our own? Depends on whether `agent-identity.sh` already takes `--identity` for `token`.
