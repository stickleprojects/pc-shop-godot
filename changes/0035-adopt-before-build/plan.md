# Plan: the review rule and the tech lead for ADR 0006

Spec: none (tooling path)

## Approach

Two documents, no code. A rule 12 in `docs/review-rules.md`, which the Claude review already applies on every push (`.sdlc/REVIEW.md` pass 6), and the tech lead's definition in `docs/tech-lead.md`. The rule is also what gets the tech lead called: a plan that writes something ourselves without its verdict is a finding.

Build or adopt: nothing is built.

The definition is not in `.claude/agents/`: CI counts a file there as code (`.sdlc/scripts/check-plan-first.sh`), outside `Tooling paths:`. The caller starts a general subagent with model `opus` and tells it to follow the file. No script finds the plans that need the call (ADR 0006 says one can): the rule does.

## Steps

1. `docs/review-rules.md`: rule 12, and its two commonest breaches in *Severity*.
2. `docs/tech-lead.md`: when it is called, what it reads, what it judges, what it returns, and the line it adds to `team-metrics.jsonl` (ADR 0005).

## Verification

- **Definition of done:** Docs only

| Proposed outcome (intent) | Check | Expected |
|---|---|---|
| ADR 0006 is accepted | `grep -n "^accepted" docs/adr/0006-build-only-what-adds-value.md`; #193 has an approving review and is merged | one line |
| Stored data has a typed config record (ADR 0006) | `grep -n "config record" docs/review-rules.md` | rule 12 has it |
| The Claude review checks the principle | `grep -n "^## 12\." docs/review-rules.md`; `.sdlc/REVIEW.md` pass 6 applies every rule in that file | one heading |
| A tech lead subagent is defined for plans | `grep -n "tech-lead.md" docs/review-rules.md`; `grep -n "opus\|team-metrics.jsonl\|caught" docs/tech-lead.md` | the rule names the file; the file names the model and the log |
| Existing code moves as changes touch it; this change migrates none | `git diff --stat origin/main -- src tools tests` | empty |
| Nothing else breaks | `make check-docs` | exit 0 |
| The paths and commands the two files name are real (Docs only) | every backticked path in rule 12 and `docs/tech-lead.md` exists, except `src/Core/Config/` and `team-metrics.jsonl`, which their first use creates, and `src/Domain`, which change 0031 creates | all found |

## Risks

- The tech lead is not a registered agent type, so only the rule makes anyone call it. If plans keep arriving without a verdict, register it (a `Tooling paths:` entry on `main` first).
- Rule 12 is judged by the Claude review; its first real trial is the next PR that hand-builds something.

Architecture decision needed: none; ADR 0006 decides it.

## Descopes

None.
