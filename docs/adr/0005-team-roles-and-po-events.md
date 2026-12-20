# ADR 0005: the team's roles, an event PO only where it adds value, and metrics that show it

## Status

accepted (Kieron Wray, 2026-12-20: "agreed on the proposal, please write a formal doc in the project (like an adr) to restructure the team on this basis, ensure there are metrics to measure improvement and value without relying on massive one-off queries"); nothing is built by this ADR. The definition, scripts and metrics log are one tooling change.

## Context

- Since 18 Dec the PO is event-based: a fresh `po` agent (Opus) runs for one event and ends. The work itself is done by one interactive session per change (the change owner), which has no definition of its own: it starts as plain `claude --name <change>`, and its rules come from a long brief that repeats the same lines each time.
- On 20 Dec the 0028, 0031 and 0032 sessions and the PO terminal reviewed every PO call. Each run cost about 60-80k tokens and 30-70 s; there were about 12 that day.
- **Value** came from decisions taken from Kieron's recorded rulings, catching rule breaks (an "Approved: Kieron" written from a menu pick), a few test-list additions, and relaying his direction.
- **Overhead** came from opinions posted before checks were green (three on #184 restated the Claude review and missed what Kieron then found: the bench look, and a test that could never fail), a second run only to request his review, opinions on items he had just decided himself, triage of mechanical findings, and calls that raced a new push.
- Kieron, 20 Dec: "a new role is another inherent claude session so it needs to add value. it might be that it could be covered by automated shell scripts instead of a real claude session, or it might need fable to run it."
- Kieron, 20 Dec, on the developers: "every pr needs to be deliberate and should hope to pass first time", and on the PO: "dont ignore stuff to achieve the one-pass target. i never asked you to not check things".

## Decision

### Roles

| Role | What it is | Model | Runs |
|---|---|---|---|
| Kieron | Product owner; the only approver | | |
| PO terminal | `claude --agent po`, where Kieron talks: briefs, `po-state`, waiting list, relays | Opus | While he talks |
| Change owner | One interactive session per change, defined by `change-owner.md`; owns the change and its PRs until merge | Opus | One per change |
| Event PO | `po` subagent for two events only (below) | Opus, unless the replay below shows Fable catches more | About one per PR |
| Developer | `developer` subagent; builds one milestone or fix | Sonnet | Per milestone |
| Claude review | CI, every push, `docs/review-rules.md` | CI | Every push |

The change owner and the event PO are different jobs: the owner does the work and raises the events; the PO judges them. Neither replaces the other, and no new session is added.

### The event PO runs for two events only

1. **A product question** the owner's docs (spec, ADRs, roadmap, recorded rulings) do not answer.
2. **One deep review of the final green head** of each PR, after the Claude review has posted. It checks what the Claude review misses: whether each changed test can fail, the pictures opened and compared with the game, Kieron's rulings and the ADRs followed, and the PR body's descopes and notes true. It checks everything it always did, and raises every real finding even if that costs another round.

It does not run for: opinions on heads that are not final, requesting review, approving routine test lists, settling mechanical review findings, or items Kieron has just decided himself.

### Scripts take the mechanical work

- `tools/tests_for_change.sh`: prints the local tests for the changed paths, from the same path rules as `tools/pr_check.sh`. It replaces PO approval of local test lists. A PO is called only for a full `make check` or a run outside what it prints. This replaces the rule of 15 Dec that every local list goes to a PO.
- `tools/ready_for_review.sh N`: checks the head is green, the Claude review has posted on it, no thread is open, the PR is not BEHIND, and a PO comment exists on that head; then requests Kieron's review and adds the waiting-list line.
- `tools/notify_kieron.py`: sends one combined Telegram from the waiting list, keeps quiet hours and the hourly rule, and stays silent while the PO terminal is live.

### The change-owner definition

A short file (about 20 lines) that points to CLAUDE.md rather than copying it: own one change in one worktree until merge; delegate building to `developer`; keep the terminal quiet; bring Kieron product choices one at a time and quote his own words for any approval; settle mechanical findings and note them on the PR; merge main and check every requirement's coverage before the first push; put new code in 0031's structure and move what you touch; use the scripts above; call a PO only for the two events; don't end with an open PR until its review is handled. New change sessions start with it (`work-on.sh` is claude-sdlc's and passes no `--agent` flag today, so the tooling change settles how). Briefs then hold only the change's own facts.

### Notes for Kieron

Any role that sees something Kieron could do, or stop doing, that would help the work adds one line to the waiting list under **For Kieron: suggestions**: what was seen, the evidence (a PR or quote), and the suggested change. Example from 20 Dec: approving #187 partway through a walkthrough meant the following push dismissed the approval. The PO terminal brings these to him one at a time at a natural break, and records his answer. They are suggestions, not chases.

### Metrics

Recorded as the work happens, one line per event, so no large one-off query is ever needed:

- **The log:** `team-metrics.jsonl` in the project's Claude memory folder (local and private, not in git). One JSON line per event.
- **Who writes it:** each event-PO run, as its last step (date, PR, event, outcome: `caught`, `decided` or `none`, one line on what); `tools/ready_for_review.sh` (date, PR, head); `tools/notify_kieron.py` (each message sent); a session adding a note for Kieron; and the PR owner when its PR merges, through `tools/team_metrics.py pr N`, which reads only that one PR's reviews and comments.
- **The summary:** `tools/team_metrics.py summary [--since DATE]` reads only the log and prints the measures below. The PO terminal runs it at the start of a talk with Kieron, at most once a week.

| Measure | From | Baseline, 20 Dec | Target |
|---|---|---|---|
| First-pass rate: share of PRs whose first Claude review has no Important finding | `pr N` at merge (the first `review-findings` marker in the edit history of the Claude review's summary comment, which each later review edits in place) | #187: 3 Important at first review | Rising; above half |
| Review rounds per PR: Claude reviews of the PR before merge (edits of that summary comment that carry the marker) | `pr N` | #184: 3 or more heads reviewed | Falling; 2 or fewer |
| Event-PO runs per PR | PO runs | 0031: 7, 0028: 3, 0032: 2 | About 1, plus product questions |
| PO value rate: share of PO runs whose outcome is `caught` or `decided` | PO runs | Most runs `none` (review of 20 Dec) | Half or more |
| Kieron-found faults: faults Kieron raises on a PR after a PO review | `pr N` (his comments and threads) | #184: 2 (the bench look, a test that could never fail) | Falling toward 0 |
| Pings to Kieron per day, and any while the PO terminal was live | `notify_kieron.py` | Several a day; one while he was in the terminal | One combined message a day or fewer; none while live |
| Waiting time: open to ready for review, and ready to merge | `ready_for_review.sh`, `pr N` | Not measured | Recorded |
| Notes for Kieron: added, answered, acted on | Notes | None | Recorded |

The deep review earns its place only while Kieron-found faults fall and the PO value rate holds. If either goes the wrong way for a month, this ADR is revisited.

### The model for the deep review

Before choosing, replay #184's misses (the bench look, a test that could never fail) through `eval-builder` with Opus and then with Fable. Fable runs the deep review only if it catches what Opus misses, because it costs more per run.

## Open

- **A menu pick as approval.** The pipeline's plan and review skills ask Kieron by menu, while CLAUDE.md bars writing "Approved:" from a menu pick. Either a pick in the PO terminal, recorded with "(picked from options)", counts as his approval, or the skills ask for typed words. Kieron decides; until then CLAUDE.md stands.
- When Kieron tells a session something directly, his latest word there beats a PO relay of something earlier.

## Alternatives considered

- **Keep the PO on every event:** catches a little more, at about four times the runs; the 20 Dec review found most runs added nothing.
- **A persistent PO session again:** replaced on 18 Dec; it costs a session for watching that scripts do.
- **No PO at all; Kieron and the Claude review only:** loses the decisions from recorded rulings and the deep review, the two things that saved him time.
- **A new reviewer session in place of the event PO:** another session with no added value over a subagent called once.

## Consequences

- CLAUDE.md *Owning a PR* and *Running tests*, `po.md` (`~/.claude/agents/po.md`, outside this repo), and the memory notes on test lists and review requests change to match, in the tooling change.
- Briefs shrink to the change's own facts.
- The three sessions running when this is accepted keep their briefs until they end.
- Fewer PO runs means a slip a PO would have caught must be caught by a script, the Claude review or the deep review; the Kieron-found measure shows whether that holds.

## Revisit when

- Kieron-found faults rise, or the PO value rate falls below a third, for a month.
- The Fable replay result is in.
- A role is added or dropped.
