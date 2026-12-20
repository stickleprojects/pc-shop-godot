# Intent: The team's roles, when the PO runs, and metrics that show it

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M3
Adjustment: 0028-team-roles
Kind: tooling

## Problem

The event PO runs for events that add nothing, mechanical work costs Claude runs, the session that owns a change has no definition, and nothing measures whether any role earns its place. [ADR 0005](../../docs/adr/0005-team-roles-and-po-events.md), *Context*, has the evidence.

## Proposed outcome

[ADR 0005](../../docs/adr/0005-team-roles-and-po-events.md)'s *Decision* is in place:

- **O1.** A change-owner definition of about 20 lines exists, and new change sessions start with it.
- **O2.** `tools/tests_for_change.sh`, `tools/ready_for_review.sh` and `tools/notify_kieron.py` do what the ADR's *Scripts take the mechanical work* says.
- **O3.** `tools/team_metrics.py` (`pr N`, `summary`) and the event log record and print the ADR's measures, reading no more than one PR at a time.
- **O4.** The waiting list has a **For Kieron: suggestions** heading.
- **O5.** CLAUDE.md, `po.md` and the memory notes on test lists and review requests say what the ADR says (its *Consequences*).

## Affected users and systems

Kieron, the PO terminal, the event PO, change-owner and developer sessions; `tools/`, `Makefile`, CLAUDE.md, the user-level agent definitions in `~/.claude/agents/`, and the project's Claude memory notes. The game is not touched.

## Constraints

- Code stays inside CLAUDE.md's `Tooling paths:`. CLAUDE.md, the agent definitions and the memory notes are instructions, not code.
- `.sdlc/` is claude-sdlc's and is not edited; no workflow changes.
- No gate is loosened: Kieron approves every PR, and `ready_for_review.sh` only requests his review.
- Until the tooling change is built, the current process stays. Sessions already running keep their briefs.

## Open questions

From the ADR's *Open*:

- Is a menu pick in the PO terminal, recorded "(picked from options)", Kieron's approval, or must the skills ask for typed words? Until he decides, CLAUDE.md stands.
- His latest word to a session directly beats an earlier PO relay (stated in the ADR; where it is written for sessions is for the plan).

Found while checking the ADR against the repo, for the plan:

- `tools/pr_check.sh`'s path rules only tell "light" from "the full check", so a `tests_for_change.sh` built on them alone would still send every code change to a PO. Which finer path rules does it add?
- How do new sessions start with the definition, given `work-on.sh` passes no `--agent`? And does the definition live in the repo or in `~/.claude/agents/`?
- Can `eval-builder` replay a PO's deep review, or only the CI review? If only the latter, how are Opus and Fable compared?
