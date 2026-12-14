# Spec: Coding standards, enforced by tools and the review

Intent: ./intent.md

## Summary

The project gets coding standards that tools check wherever a tool can, and that the Claude review checks where one can't. Roslyn analyzers, set to error severity, catch magic numbers and banned APIs in `src/` and `tests/`, so a breach shows in the editor and fails `make lint` and CI. Shared, documented test helpers (starting with `Wait.Until`) give engineers the right thing to reach for. The rules no analyzer can check (logic in `src/Game` that belongs in `src/Core`, SOLID, silent timeouts) live in a project review-rules file that the Claude review applies, with a breach rated Important. `CLAUDE.md` gets a short Conventions section that points to where each rule lives, and the guardrail habit (a review finding comes with a lint rule where one is possible) is written down. All existing code in `src/` and `tests/` is brought up to the rules, with no behaviour change. Every one of Kieron's PR #15 review comments maps to a rule, a tooling check or a review check.

## Requirements

- R1. One or more Roslyn analyzers that flag magic numbers are enabled for every C# project in the repo (`src/Core`, `src/Game`, `tests/Core`, `tests/Game`) at error severity, configured in `.editorconfig` and/or the project files, so a magic number fails the build and `make lint`.
- R2. A banned-API check (for example BannedApiAnalyzers with a `BannedSymbols.txt`) is enabled at error severity and bans the raw polling pattern that caused the PR #15 wait-loop fault (calling `AwaitMillis` outside the shared wait helper), with the reason shown in the banned-symbol message.
- R3. The analyzers and banned-API check run under `dotnet format --verify-no-changes` / `make lint` and the build on the pinned .NET SDK (`global.json`), on the laptop and in CI, alongside the existing `TreatWarningsAsErrors`, `AnalysisLevel` and `EnforceCodeStyleInBuild` settings.
- R4. Every new NuGet analyzer package has a licence that allows its use in the project, recorded beside it as the project records sourced assets (source URL, author, licence).
- R5. Shared test helpers live in one findable place in `tests/Game/Support/`, with XML documentation on every public member. `Wait.Until` (condition, timeout, and a `what` named in the failure message) is the helper for waiting, and it throws on timeout.
- R6. The wait loop at `tests/Game/Frames/LidOffFramesTest.cs` (PR #15 comment: hard-coded 200, `for` doing a `while`'s job, silent on timeout) is replaced by the shared wait helper, so it uses no unnamed number, uses a `while`-style wait, and fails with a named reason on timeout.
- R7. The magic numbers at `tests/Game/CameraTest.cs` (PR #15 comment: "suspicious magic numbers, these should at least be const or config") are replaced by named constants or config values whose name or comment says why the value is what it is.
- R8. Every magic number in `src/Core`, `src/Game` and `tests/` that the analyzer flags is a named constant, or comes from config, and its name or a comment says why it is that value. Test code follows the same rule unless the spec's open question on test code is decided otherwise.
- R9. Logic in `src/Game` is limited to wiring nodes, input and drawing to `src/Core`. Any decision, state machine or arithmetic beyond simple glue that exists in `src/Game` when this change ships is moved to `src/Core`, with xUnit tests, and `src/Core` still references no Godot assembly.
- R10. Project review rules are written in a project file (`docs/review-rules.md`, or `.sdlc-local/REVIEW.md` if the product owner so decides), never in `.sdlc/REVIEW.md`. They state, with examples, the conventions no analyzer covers: minimal code in `src/Game`, no magic numbers, SOLID (as a short list of named smells), and fail loudly (no silent timeouts).
- R11. A breach of the coding standards (a magic number, logic in `src/Game` that belongs in `src/Core`, a SOLID problem, a silent timeout) is rated Important in the review rules, and pure style or naming is rated Nit.
- R12. `CLAUDE.md` has a short Conventions section (about 5 lines) giving the intent of the rules and pointing at where they live (analyzer settings, helpers, review rules) without restating them.
- R13. The guardrail habit is written down where engineers and Claude will meet it: when a review finds a pattern, its fix comes with a lint or analyzer rule where one is possible.
- R14. Bringing existing code up to the rules changes no game behaviour: `make coverage` still meets 90% lines and 80% branches, and the in-engine and frame suites pass.
- R15. `make lint` and `make check` pass on the result, and no analyzer suppression (`#pragma warning disable`, `[SuppressMessage]`, or a severity lowered in `.editorconfig` for first-party code) exists unless it is listed in the spec's or plan's approved suppressions with its reason.
- R16. Each of Kieron's PR #15 review comments is mapped to the rule, tooling check or review check that covers it, in a place the review and engineers can read (the review-rules file).

## Acceptance criteria

- AC1 (R1): Adding `var x = 42;`-style code with an unnamed numeric literal (outside the allowed trivial values chosen by the plan) to a file in each of `src/Core`, `src/Game`, `tests/Core` and `tests/Game` makes `make lint` exit non-zero, naming the magic-number rule; removing it makes `make lint` exit 0.
- AC2 (R1): The magic-number rule's severity is `error` in the configuration (checked by reading the effective `.editorconfig` / project settings), not `warning`.
- AC3 (R2): Calling `AwaitMillis` from a test file other than the shared wait helper makes the build fail with a banned-symbol error whose message names `Wait.Until`; the wait helper itself compiles.
- AC4 (R3): `make lint` exits 0 on a clean checkout of the final branch, and the same command passes in the CI lint job.
- AC5 (R3): The build (`dotnet build PcShop.csproj` and the Core projects) exits 0 with `TreatWarningsAsErrors` still true and the analyzers active.
- AC6 (R4): Each added NuGet analyzer package has an entry (source URL, author, licence) in a `README.md` or equivalent beside it, and the licence is one that permits use in the project.
- AC7 (R5): `tests/Game/Support/` contains `Wait` with `Until`; every public member there has an XML doc comment (enforced by the documentation analyzer, so a missing one fails `make lint`).
- AC8 (R5): An in-engine test shows `Wait.Until` returns at once when the condition is already true, returns when it becomes true within the timeout, and throws a `TimeoutException` containing the `what` text when it doesn't.
- AC9 (R6): `tests/Game/Frames/LidOffFramesTest.cs` contains no `for` loop around `AwaitMillis`, no bare `200`, and calls `Wait.Until`; the frame suite for that test passes under `make frames`.
- AC10 (R6): With the condition made never true (checked in a throwaway edit or a test of the helper), the lid-off wait fails the test with the named reason rather than carrying on.
- AC11 (R7): `tests/Game/CameraTest.cs` has no unnamed numeric literal other than the plan's allowed trivial values, each constant has a name or comment giving its reason, and `make test-game FILTER=CameraTest` passes.
- AC12 (R8): `make lint` exits 0 with the magic-number analyzer on and no unapproved suppressions in `src/` or `tests/`.
- AC13 (R9): A review of `src/Game` against the review rule finds no decision, state machine or arithmetic beyond glue; each piece moved is in `src/Core` with an xUnit test, and `NoGodotReferenceTests` passes.
- AC14 (R9): `make coverage` exits 0 (90% lines, 80% branches) with the moved logic included.
- AC15 (R10): `docs/review-rules.md` (or `.sdlc-local/REVIEW.md`) exists, covers minimal code in `src/Game`, no magic numbers, SOLID and fail loudly, each with at least one example, and `git diff` of the change shows no edit to `.sdlc/REVIEW.md` or other framework-owned files.
- AC16 (R11): The review-rules file states "Important" for each of the four breach kinds and "Nit" for pure style or naming (checked by reading the file).
- AC17 (R12): `CLAUDE.md` has a Conventions section of about 5 lines (at most 8) that links or points to the analyzer settings, the shared helpers and the review rules.
- AC18 (R13): The guardrail habit appears in `CLAUDE.md` and in the review rules (or the file the plan names), stating that a review finding's fix comes with a lint or analyzer rule where one is possible.
- AC19 (R14): `make test` and `make frames` (through `~/.local/bin/heavy`) exit 0 on the final branch.
- AC20 (R15): `make check` exits 0, and a search for `#pragma warning disable`, `SuppressMessage` and lowered severities under `src/` and `tests/` finds only entries listed with an approval in the plan.
- AC21 (R16): The review-rules file lists both PR #15 comments (`LidOffFramesTest.cs` line 110 and `CameraTest.cs` line 119), and any others the product owner adds before the spec merges, each with the rule or check that covers it.

## Policy concerns

Checked `sdlc-security-policy`: the only item that touches it is the new NuGet analyzer packages (external dependencies). They are build-time analyzers that don't ship in the game; they need a recorded licence (R4/AC6) and a pinned version. No conflict with any policy was found.

Raised for the product owner:

- I couldn't read Kieron's PR #15 review comments directly (the GitHub call was denied in CI), so this spec covers only the two comments quoted in the intent. If more comments were added, they need adding to R16/AC21 (and a rule each) before this merges.

## Open questions

Left for the product owner, not decided here (the requirements above hold whichever way each goes):

- **The analyzer set:** which analyzers and rules exactly (SonarAnalyzer.CSharp S109, Roslyn's own, others), and which literals are allowed without a name (0, 1, -1?).
- **Test code:** the same magic-number rule as `src/`, or a looser one (for example allowing literal test data)? R8 assumes the same rule.
- **Config-sourced values:** a constant class per feature, a Godot settings resource, or something else.
- **SOLID:** how it is made checkable (examples, a short list of named smells, or something else). R10 assumes a short list of named smells with examples.
- **The review rules' home:** `docs/review-rules.md` (applied by the standard review) or `.sdlc-local/REVIEW.md` (full override). R10 assumes `docs/review-rules.md`.
- **Approved suppressions:** whether any are allowed at all, and who approves them (R15 requires each to be listed with an approval).

## Out of scope

- Changing any game behaviour, art, or models.
- Hard metrics for "minimal code in `src/Game`" (the review judges it against the written rule).
- Editing `.sdlc/REVIEW.md` or any other framework-owned file.
- Rules for languages other than C#, and shader or GDScript linting.
