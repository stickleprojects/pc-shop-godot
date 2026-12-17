# Plan: Give the PO agent its own GitHub App

<!-- Stage 3 (Build). Produced against intent.md, approved by the engineer before any code is written. -->

Spec: none (tooling path)
Approved: Kieron, 2026-12-17 (in the session)

## Approach

The PO gets a second App of its own, `pc-shop-godot-po-claude`, as identity `po` beside `agent`. It is created by hand, not with the manifest flow: that flow always asks for the wide permission set of the `agent` App (contents and workflows write) and always writes the `agent` identity, and `.sdlc/` is not ours to change. Permissions: contents read, pull_requests write, issues write, and metadata, checks and statuses read. No contents or workflows write.

A session's `gh` is a shim that pins the `agent` token on every call, so `GH_TOKEN=… gh` would be overridden. The PO calls `tools/as_po.sh gh <args>` instead. It gets the `po` token from `.sdlc/scripts/agent-identity.sh token` (config `~/.config/sdlc/<repo>/po.env`, never the session's `SDLC_AGENT_CONFIG`) and runs the real `gh` with it, for that call only. The call is written `as_po.sh gh pr review …` so that `gh pr review` stays visible, with a space before `gh`, to the production-gate hook, which already blocks `--approve`, `event=APPROVE`, `gh pr merge` and the merge endpoint. If `po` isn't configured it fails; it never falls back to `agent` or to Kieron's login.

Build or adopt: nothing to adopt; this uses `agent-identity.sh` as it is, plus one small script.

## Steps

1. `tools/as_po.sh` and `tools/tests/as_po_test.sh` (run from `tools/tests/run.sh`, so by `make test-tools`).
2. README: a section on the PO's App (the creation checklist, the permissions, the limits, how the PO calls it). `CLAUDE.md` gets one line if it needs it.
3. Update `~/.claude/agents/po.md` (outside the repo): call `tools/as_po.sh gh …`, sign `— Claude (PO)`, never @-mention, dismiss its own request-changes through the dismissals endpoint.
4. After the merge, by Kieron: create and install the App from the README checklist, then run `.sdlc/scripts/agent-identity.sh setup --identity po --app-id <id> --key <pem>` himself, so the key never passes through Claude. Claude then runs `doctor` and reads the token's permission list.
5. The trial, with Kieron's OK on the day: a throwaway docs-only PR; a comment and a request-changes as `po`; record whether it blocks the merge, whether `po` can dismiss its own review, and which workflows run; a write attempt with the `po` token is refused; close the PR and delete the branch. The result goes into the README (a short follow-up PR).

## Verification

- **Definition of done:** Any code, Command or CLI, Docs only.

| Outcome | Test | Expected |
|---|---|---|
| O1 own bot | Trial (step 5): the author of the comment and review | `pc-shop-godot-po-claude[bot]`, beside an `agent` comment from the same session |
| O2 narrow | `doctor`, the token's permission list, and a refused write in the trial | no contents or workflows write; the write attempt returns 403 |
| O2 no approve, no merge | `as_po_test.sh`, cases `approve_is_blocked`, `merge_is_blocked`, `request_changes_is_allowed`, `comment_is_allowed`: the production-gate hook given each command written the PO's way | approve forms and merge forms exit 2; request-changes and comments exit 0 |
| O3 per command | `as_po_test.sh`, cases `uses_po_config_not_session_config`, `runs_gh_with_po_token`, `refuses_other_commands`; and the trial | `gh` gets the `po` token and the arguments; the session's own `gh` still acts as `agent` |
| O3 no fallback | `as_po_test.sh`, case `no_po_config_fails` | non-zero exit, a message, and `gh` is not run |
| O4 not stranded | Trial: `po` dismisses its own request-changes through the dismissals endpoint | `reviewDecision` is back to what it was before; whether it blocked the merge is recorded |
| O5 no loops | Trial: the workflow runs that start after the comment and the review | no Claude review, spec run or fixing agent starts; any run that does start is recorded |
| O6 nothing created | Nothing is made on GitHub before Kieron says go; he creates the App | the App exists only after his clicks |

Before the PR: `make test-tools`, shellcheck (`make lint`) and `make validate`. The README change is covered by `make check-docs`.

## Risks

- GitHub has no permission that separates approving from requesting changes: both come with pull_requests write. So "the PO can't approve" is held by the production-gate hook, which reads command text and stops honest mistakes, not a determined bypass; and by Kieron's approval being required to merge.
- Whether a request-changes from a second App blocks the merge, and whether the App can dismiss it, can't be read with a token (branch protection returns 403 for the App). The trial answers it. If it blocks and can't be dismissed, the PO falls back to comments only.
- A PO review triggers `check-after-review` and `descopes` (`pull_request_review`). Both say a bot's review changes nothing; the trial confirms it.
- The `po` token lasts one hour and is cached, as the `agent` one is.
- No ADR trigger is met. No ADR covers this and it builds nothing a library provides.

## Descopes

- Human check: Kieron creates and installs the App by the README checklist and runs `setup` himself; `doctor` then passes, because the creation needs his GitHub login and the key must not pass through Claude. Approved: Kieron, 2026-12-17.
- Human check: one trial on a throwaway docs-only PR (a request-changes and its dismissal, the workflow runs, a refused write), with Kieron's OK on the day, because it needs the real App and a real PR, and a workflow to repeat it in CI is not ours to add. Approved: Kieron, 2026-12-17.
- Descope: no stronger block on approving and merging than the production-gate hook plus Kieron's required approval, because GitHub gives approving and requesting changes the same permission. Approved: Kieron, 2026-12-17.
- Descope: the changes to `~/.claude/agents/po.md` are not in the PR or in CI, because the file is outside the repo; the trial is its only check. Approved: Kieron, 2026-12-17.
