# Spec: Coding standards, enforced by tools and the review

Intent: ./intent.md

## Summary

The project gets coding standards that tools check wherever a tool can, and that the Claude review checks where one can't. Roslyn analyzers, set to error severity, catch magic numbers and banned APIs in `src/` and `tests/`, so a breach shows in the editor and fails `make lint` and CI. Shared, documented test helpers (starting with `Wait.Until`) give engineers the right thing to reach for. The rules no analyzer can check (logic in `src/Game` that belongs in `src/Core`, SOLID, silent timeouts) live in a project review-rules file that the Claude review applies, with a breach rated Important. `CLAUDE.md` gets a short Conventions section that points to where each rule lives, and the guardrail habit (a review finding comes with a lint rule where one is possible) is written down. All existing code in `src/` and `tests/` is brought up to the rules, with no behaviour change. Every one of Kieron's 13 PR #15 review comments maps to a rule, a tooling check or a review check, including three rules they raised beyond magic numbers: scene lookups that fail loudly, guarded division, and values shared between tests kept as one constant.

## Requirements

- R1. One or more Roslyn analyzers that flag magic numbers are enabled for every C# project in the repo (`src/Core`, `src/Game`, `tests/Core`, `tests/Game`) at error severity, configured in `.editorconfig` and/or the project files, so a magic number fails the build and `make lint`.
- R2. A banned-API check (for example BannedApiAnalyzers with a `BannedSymbols.txt`) is enabled at error severity and bans the raw polling pattern that caused the PR #15 wait-loop fault (calling `AwaitMillis` outside the shared wait helper), with the reason shown in the banned-symbol message.
- R3. The analyzers and banned-API check run under `dotnet format --verify-no-changes` / `make lint` and the build on the pinned .NET SDK (`global.json`), on the laptop and in CI, alongside the existing `TreatWarningsAsErrors`, `AnalysisLevel` and `EnforceCodeStyleInBuild` settings.
- R4. Every new NuGet analyzer package has a licence that allows its use in the project, recorded beside it as the project records sourced assets (source URL, author, licence).
- R5. Shared test helpers live in one findable place in `tests/Game/Support/`, with XML documentation on every public member. `Wait.Until` (condition, timeout, and a `what` named in the failure message) is the helper for waiting, and it throws on timeout.
- R6. The wait loop at `tests/Game/Frames/LidOffFramesTest.cs` (PR #15 comment: hard-coded 200, `for` doing a `while`'s job, silent on timeout) is replaced by the shared wait helper, so it uses no unnamed number, uses a `while`-style wait, and fails with a named reason on timeout.
- R7. The magic numbers at `tests/Game/CameraTest.cs` (PR #15 comment: "suspicious magic numbers, these should at least be const or config") are replaced by named constants or config values whose name or comment says why the value is what it is.
- R8. Every magic number in `src/Core`, `src/Game` and `tests/` that the analyzer flags is a named constant, or comes from config, and its name or a comment says why it is that value. Only `0`, `1` and `-1` may appear unnamed. Test code follows the same rule; literal test data passed as test-case arguments (for example `[TestCase(3, 4)]`) is data, not a tuning value, and is allowed. A named value is a `const` in the class that uses it, or in a shared static class in `tests/Game/Support/` (or `src/Core`) when more than one file uses it; it moves to config only when a change needs it to be tunable.
- R9. Logic in `src/Game` is limited to wiring nodes, input and drawing to `src/Core`. Any decision, state machine or arithmetic beyond simple glue that exists in `src/Game` when this change ships is moved to `src/Core`, with xUnit tests. `src/Core` still runs without the engine: its only Godot reference is the `GodotSharp` package, used for the allowlisted value types of R20.
- R10. Project review rules are written in a project file (`docs/review-rules.md`, or `.sdlc-local/REVIEW.md` if the product owner so decides), never in `.sdlc/REVIEW.md`. They state, with examples, the conventions no analyzer covers: minimal code in `src/Game`, no magic numbers, SOLID (as a short list of named smells), and fail loudly (no silent timeouts).
- R11. A breach of the coding standards (a magic number, logic in `src/Game` that belongs in `src/Core`, a SOLID problem, a silent timeout) is rated Important in the review rules, and pure style or naming is rated Nit.
- R12. `CLAUDE.md` has a short Conventions section (about 5 lines) giving the intent of the rules and pointing at where they live (analyzer settings, helpers, review rules) without restating them.
- R13. The guardrail habit is written down where engineers and Claude will meet it: when a review finds a pattern, its fix comes with a lint or analyzer rule where one is possible.
- R14. Bringing existing code up to the rules changes no game behaviour: `make coverage` still meets 90% lines and 80% branches, and the in-engine and frame suites pass.
- R15. `make lint` and `make check` pass on the result, and no analyzer suppression (`#pragma warning disable`, `[SuppressMessage]`, or a severity lowered in `.editorconfig` for first-party code) exists unless it is listed in the plan with its reason and approved by the product owner. The existing test-only relaxations in `.editorconfig` (CA1707, CA1861, CA1822 under `tests/`) stay and are listed as approved.
- R16. Each of Kieron's 13 PR #15 review comments is mapped to the rule, tooling check or review check that covers it, in a place the review and engineers can read (the review-rules file):
  `LidOffFramesTest.cs:110` (hard-coded 200, a `for` doing a `while`'s job, silent on timeout); `CameraTest.cs:106` (a missing `BenchModel` would give a poor error); `CameraTest.cs:107` (might this be null, and how would we know); `CameraTest.cs:113` (the ±400: config or const, and should other tests use it); `CameraTest.cs:116` (the 2 frames); `CameraTest.cs:117` (the 32); `CameraTest.cs:119` (suspicious magic numbers); `CameraTest.cs:128` (what avoids a divide by zero); `CoverTest.cs:88` (replace 200 with the wait helper); `CoverTest.cs:99` (magic number 2); `CoverTest.cs:220` and `CoverTest.cs:331` (the epsilons); `CoverTest.cs:345` (the 1.0).
- R17. Scene lookups in tests fail loudly: a test finds a node through a shared helper in `tests/Game/Support/` that throws, naming the missing node and where it looked, when the node is absent or of the wrong type. Calling `FindChild` or `GetNode` directly from a test, or using the null-forgiving `!` on a lookup's result, is not allowed; the direct calls are banned by the banned-API check with a message naming the helper.
- R18. Every division in `src/` and `tests/` whose divisor could be zero is guarded (the zero case handled or asserted with a named reason) or has a comment saying why the divisor can't be zero. The review rules state this, with a breach rated Important.
- R19. A value that more than one test file uses (for example the camera drag distance, the frame-settle count or a comparison epsilon) is one shared named constant in `tests/Game/Support/`, not repeated literals or per-file copies.

- R20. `src/Core` may use only these Godot types, from the `GodotSharp` package at Godot's pinned version: `Vector2`, `Vector2I`, `Vector3`, `Vector3I`, `Vector4`, `Basis`, `Quaternion`, `Transform2D`, `Transform3D`, `Aabb`, `Rect2`, `Rect2I`, `Plane`, `Color`, `Colors` and `Mathf` (ADR 0001, Amendment 1). Any other `Godot` symbol in `src/Core` fails the build, naming the rule, and a test that reads `PcShop.Core`'s type references fails on any Godot type outside the allowlist; it replaces `NoGodotReferenceTests`. Moved and new Core code uses these types where it works with vectors, boxes or colours, instead of loose numbers.
## Acceptance criteria

- AC1 (R1): Adding `var x = 42;`-style code with an unnamed numeric literal (other than `0`, `1` and `-1`) to a file in each of `src/Core`, `src/Game`, `tests/Core` and `tests/Game` makes `make lint` exit non-zero, naming the magic-number rule; removing it makes `make lint` exit 0.
- AC1a (R1): Adding the same unnamed literal to a file in each of the four projects makes `dotnet build` of that project exit non-zero, naming the magic-number rule.
- AC1b (R8): An unnamed `2` and an unnamed `0.5` in a file in each of the four projects fail the build naming the magic-number rule, while `0`, `1` and `-1` pass.
- AC1c (R8): `[TestCase(3, 4)]` on a test in `tests/Core` and in `tests/Game` passes `make lint`, while the same literals in a test body fail it.
- Untestable (R8): "it moves to config only when a change needs it to be tunable" because whether a value needs to be tunable is a judgement the review makes against the review rules.
- AC2 (R1): The magic-number rule's severity is `error` in the configuration (checked by reading the effective `.editorconfig` / project settings), not `warning`.
- AC3 (R2): Calling `AwaitMillis` from a test file other than the shared wait helper makes the build fail with a banned-symbol error whose message names `Wait.Until`; the wait helper itself compiles.
- AC4 (R3): `make lint` exits 0 on a clean checkout of the final branch, and the same command passes in the CI lint job.
- AC4a (R3): `make lint` and `make check` pass with the SDK that `global.json` selects, and `global.json` is unchanged by this change.
- AC5 (R3): The build (`dotnet build PcShop.csproj` and the Core projects) exits 0 with `TreatWarningsAsErrors` still true and the analyzers active.
- AC5a (R3): `Directory.Build.props` still sets `AnalysisLevel` (`latest-recommended`) and `EnforceCodeStyleInBuild` after the change, and the magic-number rule is reported by the build with them on.
- AC6 (R4): Each added NuGet analyzer package has an entry (source URL, author, licence) in a `README.md` or equivalent beside it, and the licence is one that permits use in the project.
- AC7 (R5): `tests/Game/Support/` contains `Wait` with `Until`; every public member there has an XML doc comment (enforced by the documentation analyzer, so a missing one fails `make lint`).
- AC8 (R5): An in-engine test shows `Wait.Until` returns at once when the condition is already true, returns when it becomes true within the timeout, and throws a `TimeoutException` containing the `what` text when it doesn't.
- AC9 (R6): `tests/Game/Frames/LidOffFramesTest.cs` contains no `for` loop around `AwaitMillis`, calls `Wait.Until`, and has no numeric literal in its wait other than `0`, `1` or `-1`: the timeout and step are named constants. The frame suite for that test passes under `make frames`.
- AC10 (R6): With the condition made never true (checked in a throwaway edit or a test of the helper), the lid-off wait fails the test with the named reason rather than carrying on.
- AC11 (R7): `tests/Game/CameraTest.cs` has no unnamed numeric literal other than `0`, `1` and `-1`, each constant has a name or comment giving its reason, and `make test-game FILTER=CameraTest` passes.
- AC11a (R8): `tests/Game/CoverTest.cs` has no unnamed numeric literal other than `0`, `1` and `-1` (the 2 at line 99, the epsilons at lines 220 and 331 and the 1.0 at line 345 in PR #15 are named), and `make test-game FILTER=CoverTest` passes.
- AC12 (R8): `make lint` exits 0 with the magic-number analyzer on and no unapproved suppressions in `src/` or `tests/`.
- AC12a (R8): Each constant this change adds has a name or a comment giving the reason for its value, checked by the review against the review rules.
- AC13 (R9): A review of `src/Game` against the review rule finds no decision, state machine or arithmetic beyond glue; each piece moved is in `src/Core` with an xUnit test, and the Core xUnit suite runs with no Godot engine present (`make coverage`, which starts no Godot process).
- AC14 (R9): `make coverage` exits 0 (90% lines, 80% branches) with the moved logic included.
- AC15 (R10): `docs/review-rules.md` (or `.sdlc-local/REVIEW.md`) exists, covers minimal code in `src/Game`, no magic numbers, SOLID and fail loudly, each with at least one example; its SOLID section lists named smells (for example a class with two reasons to change, a `switch` on type, an interface a caller only half uses), each with an example; and `git diff` of the change shows no edit to `.sdlc/REVIEW.md` or other framework-owned files.
- AC16 (R11): The review-rules file states "Important" for each of the four breach kinds and "Nit" for pure style or naming (checked by reading the file).
- AC17 (R12): `CLAUDE.md` has a Conventions section of about 5 lines (at most 8) that links or points to the analyzer settings, the shared helpers and the review rules, states the purpose of the rules in one line, and spells out none of the rules the review-rules file spells out.
- AC18 (R13): The guardrail habit appears in `CLAUDE.md` and in the review rules (or the file the plan names), stating that a review finding's fix comes with a lint or analyzer rule where one is possible.
- AC19 (R14): `make test` and `make frames` (through `~/.local/bin/heavy`) exit 0 on the final branch.
- AC20 (R15): `make check` exits 0, and a search for `#pragma warning disable`, `SuppressMessage` and lowered severities under `src/` and `tests/` finds only entries listed with an approval in the plan.
- AC20a (R15): `.editorconfig` still sets CA1707, CA1861 and CA1822 for `tests/` and lowers no other first-party severity, and the plan lists these three as approved by the product owner.
- AC21 (R16): The review-rules file lists all 13 PR #15 comments named in R16, each with the rule or check that covers it.
- AC22 (R17): `tests/Game/Support/` has the lookup helper with an in-engine test showing it returns the node when present and throws an exception naming the node and where it looked when the node is missing or of the wrong type; `CameraTest.cs` finds `BenchModel` through it.
- AC23 (R17): Calling `FindChild` or `GetNode` directly in a test file makes the build fail with a banned-symbol error naming the lookup helper, and a search of `tests/` finds no `!` applied to a lookup's result.
- AC24 (R18): The review-rules file states the guarded-division rule as Important with an example; the division at `CameraTest.cs` (PR #15 line 128) is guarded or carries a comment saying why its divisor can't be zero, and a review of `src/` and `tests/` against the rule finds no unguarded division.
- AC25 (R19): The camera drag distance (PR #15's ±400), the frame-settle count and the comparison epsilons each exist as one named constant in `tests/Game/Support/`, and a search of `tests/` finds no other file defining the same value under another name.

- AC26 (R20): Adding a use of `Godot.Node` (and, separately, `Godot.GD`) to a file in `src/Core` makes `dotnet build` of `PcShop.Core` and `make lint` exit non-zero, naming the allowlist rule; a use of `Godot.Vector3` builds.
- AC26a (R20): A Core fixture file using each of the 16 listed types builds with `dotnet build` and passes the allowlist test.
- AC27 (R20): The allowlist test passes on the final branch, and fails (checked in a throwaway edit or a test fixture) when `PcShop.Core` references a Godot type outside the allowlist; `NoGodotReferenceTests` no longer exists.
- AC28 (R20): `src/Core/PcShop.Core.csproj` references `GodotSharp` at the version in `tools/godot/version.env`, and no other Godot package (`GodotSharpEditor`, `Godot.NET.Sdk`).
- AC29 (R20): The Core types that take or return positions, directions, boxes or colours after this change use the allowlisted Godot types, not separate float parameters, checked by the review against the review rules.
## Policy concerns

Checked `sdlc-security-policy`: the only item that touches it is the new NuGet analyzer packages (external dependencies). They are build-time analyzers that don't ship in the game; they need a recorded licence (R4/AC6) and a pinned version. No conflict with any policy was found.

Raised for the product owner:

- CI couldn't read Kieron's PR #15 review comments when this spec was generated, so it first covered only the two quoted in the intent. All 13 were read on 14 Dec 2026 and are now mapped (R16, AC21), with three new rules (R17–R19) for the ones magic numbers don't cover.

## Product owner decisions

Decided by Kieron on 14 Dec 2026, in the review of PR #18:

- **PR #15 comments:** all 13 are mapped (R16), and the ones magic numbers don't cover get rules of their own: lookups that fail loudly, with direct lookups banned in tests (R17), guarded division (R18) and shared test constants (R19).
- **Clause coverage (review findings):** criteria added for a magic number failing the build (AC1a), the pinned SDK (AC4a), the existing build settings (AC5a), the whole lid-off wait (AC9), CoverTest's literals (AC11a), each new constant's reason, checked in review (AC12a), SOLID as named smells (AC15) and the Conventions section's purpose and brevity (AC17).
- **The analyzer set:** the plan picks the analyzer (meeting R4's licence rule). Only `0`, `1` and `-1` may appear unnamed (AC1, AC1b, AC11); test-case arguments are allowed (AC1c).
- **Test code:** the same magic-number rule as `src/`; literal test data in test-case arguments is allowed.
- **Where named values live:** a `const` beside its use, or a shared static class when more than one file uses it; config only when a change needs the value tunable.
- **SOLID:** a short list of named smells, each with an example.
- **The review rules' home:** `docs/review-rules.md`, applied by the standard review.
- **Godot value types in the core** (14 Dec 2026, while planning, after a spike proved they run without the engine): `src/Core` may use an allowlist of Godot's managed value types (R20). ADR 0001 is amended to match (Amendment 1).
- **Suppressions:** none unless the plan lists it with its reason and the product owner approves it; the existing test-only `.editorconfig` relaxations stay, listed as approved (AC20a).

## Out of scope

- Changing any game behaviour, art, or models.
- Hard metrics for "minimal code in `src/Game`" (the review judges it against the written rule).
- Editing `.sdlc/REVIEW.md` or any other framework-owned file.
- Rules for languages other than C#, and shader or GDScript linting.
