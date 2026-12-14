# Intent: Coding standards, enforced by tools and the review

<!-- Stage 1 (Plan). Drafted by Claude from the originator's brainstorm, corrected by the
originator, accepted by the product owner. Merging this file triggers spec generation. -->

Originator: Kieron
Product owner: Kieron
Milestone: M1
Adjustment: 0004-coding-standards

## Problem

The project has no written coding standards, and nothing checks the code against any.

On PR #15 Kieron left a review comment on a test wait loop, `for (var i = 0; i < 200 && cover.Trip.Running; i++) await AwaitMillis(40)`. It has three faults: a hard-coded 200 with no name or reason, a `for` loop doing a `while` loop's job, and on timeout it carries on silently instead of failing. The Claude review (`.sdlc/REVIEW.md`) passed it. That review checks a change against its spec and plan, treats style as a Nit at most (and caps Nits at 3), and knows nothing about this project's conventions, so it had no rule to hold the loop to. (The loop itself is being fixed in a separate small PR that adds a `Wait.Until` test helper; this change doesn't make that fix, but can cite it as the first example of the pattern.)

This hurts most in the Godot layer, `src/Game`. It has no line coverage, only in-engine tests (an approved descope in change 0001's plan), so logic that drifts into it is logic that is hard to test. Nothing today stops that drift, and M2 is about to add much more code.

**Source examples.** Kieron's review comments on the merged PR #15 are the example set these standards must cover. He is adding them as worked examples, so more may arrive after this intent is written; the spec takes every one there when it is written, and turns each into a rule, a tooling check or a review check. Those there so far:

- [`tests/Game/Frames/LidOffFramesTest.cs`, line 110](https://github.com/stickleprojects/pc-shop-godot/pull/15#discussion_r4907524018): the wait loop above. "why is this hardcoded as 200 … this is a while loop why not use one? we should error if we run out".
- [`tests/Game/CameraTest.cs`, line 119](https://github.com/stickleprojects/pc-shop-godot/pull/15#discussion_r4907538784): "suspicious magic numbers, these should at least be const or config".

## Proposed outcome

Coding standards exist, and they are built into the way code is written and reviewed, so a breach shows up while coding or in the review, not in a person's comment after the fact.

- **Discovery over a giant rulebook.** Kieron doesn't want "9 billion rules in markdown". Every rule that a tool can check is checked by a tool, so it shows up in the editor and fails `make lint` (and so CI) rather than living only in a document. Candidates, for the spec to settle:
  - Roslyn analyzers: SonarAnalyzer.CSharp (for example rule S109, magic numbers), Microsoft's BannedApiAnalyzers with a `BannedSymbols.txt` (for example raw `AwaitMillis` outside the wait helper), and `.editorconfig` severities.
  - Shared helpers that are easy to find, with XML docs, for example in `tests/Game/Support/` (the `Wait.Until` helper is the first).
- **The rules, in short:**
  - **Minimal code in `src/Game`.** It only wires nodes, input and drawing to `src/Core`. Any decision, state machine or arithmetic beyond simple glue lives in `src/Core`, with xUnit tests. There is no hard metric for this: the review judges it against a written rule with examples.
  - **No magic numbers.** Every value is a named constant or comes from config, and its name or a comment says why it is that value.
  - **SOLID principles.**
  - **Fail loudly.** Timeouts and waits fail with a named reason; nothing gives up silently.
- **Every source example is covered.** Each of Kieron's PR #15 review comments maps to a rule, a tooling check or a review check, and the code it points at meets that rule.
- **A short Conventions section in `CLAUDE.md`:** the intent of the rules in about 5 lines, pointing at where they live (the analyzer settings, the helpers, the review rules), not restating them.
- **The guardrail habit.** When a review finds a pattern, its fix comes with a lint or analyzer rule where one is possible, so the same pattern can't come back. The habit is written down where engineers and Claude will meet it.
- **The Claude review checks what the tools can't.** It reviews each code PR against the conventions no analyzer covers (logic in `src/Game` that belongs in `src/Core`, SOLID, silent timeouts, and anything else the spec leaves to judgement). The framework offers two homes for this, and the choice is left to the spec (see Open questions):
  - project rules in `docs/review-rules.md`, which `.sdlc/REVIEW.md` applies in its project-rules pass, at the severity the file gives each rule; or
  - a project override of the whole review, `.sdlc-local/REVIEW.md` (`.sdlc/docs/overrides.md`).
- **Severity (decided by Kieron).** A breach of the coding standards (a magic number, logic in `src/Game` that belongs in `src/Core`, a SOLID problem, a silent timeout) is **Important**: it blocks the merge until it is fixed or the engineer records a decision. Pure style or naming stays a Nit.
- **Existing code is brought up to the rules (decided by Kieron).** All existing code in `src/` and `tests/` meets the rules when this change ships, and the analyzers start as errors, not warnings. `make lint` and CI pass on the result with no suppressions that nobody approved.

## Affected users and systems

- **Engineers and Claude sessions writing code:** new analyzer errors in the editor and in `make lint`, shared helpers to use, and a Conventions section in `CLAUDE.md`.
- **The Claude review** (`.github/workflows/sdlc-claude-review.yml`, `.sdlc/REVIEW.md`): gains the project's conventions, through `docs/review-rules.md` or `.sdlc-local/REVIEW.md`.
- **The build:** `Directory.Build.props`, the `.csproj` files, `.editorconfig`, and perhaps a `BannedSymbols.txt`; new NuGet analyzer packages.
- **Code:** everything in `src/Core`, `src/Game` and `tests/` that breaks a rule is changed to meet it. The game's behaviour doesn't change.
- **CI:** `make lint` and `make check` run the analyzers.
- Players notice nothing.

## Constraints

- **Lint and CI.** The analyzers work with `dotnet format --verify-no-changes` and `make lint` on the pinned .NET SDK (`global.json`), on the laptop and in CI. The build already sets `TreatWarningsAsErrors`, `AnalysisLevel` `latest-recommended` and `EnforceCodeStyleInBuild` (`Directory.Build.props`); the new rules fit with those.
- **Licences.** Any new NuGet package has a licence that allows its use in this project, recorded as the project records sourced assets.
- **`src/Core` runs without the engine.** It uses only the allowlisted Godot value types (ADR 0001, Amendment 1, decided 14 Dec 2026). Moving logic out of `src/Game` into `src/Core` must not bring any other Godot type with it.
- **Coverage.** Logic moved into `src/Core` is covered by xUnit tests, and `make coverage` keeps its 90% lines and 80% branches.
- **No behaviour change.** Bringing existing code up to the rules changes no game behaviour; the in-engine and frame suites still pass.
- **Not the tooling path.** The change touches `src/`, `tests/`, the project files, `CLAUDE.md` and the review rules, which are outside `Tooling paths:` (`tools/ .github/actions/ Makefile`), so it takes the normal path with a spec.
- **The shared laptop.** Heavy runs (`make test`, `make frames`, `make check`) go through `~/.local/bin/heavy`.
- **The framework's own files aren't edited.** Project rules go in a project file (`docs/review-rules.md` or `.sdlc-local/`), never in `.sdlc/REVIEW.md`, which the pipeline sync owns.

## Open questions

- **The analyzer set:** which analyzers and rules exactly, and which literals S109 (or its equivalent) allows without a name (0, 1, -1?).
- **Test code:** does it get the same magic-number rule, or a looser one (for example, allowing literal test data)?
- **Config-sourced values:** how they are organised: a constant class per feature, a Godot settings resource, or something else.
- **SOLID:** how it is made checkable in review without becoming vague (examples, a short list of named smells, or something else).
- **The review rules' home:** `docs/review-rules.md` (project rules applied by the standard review) or `.sdlc-local/REVIEW.md` (a full override of the review).
