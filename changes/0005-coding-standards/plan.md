# Plan: Coding standards, enforced by tools and the review

Spec: ./spec.md

## Context

PR #15's review found magic numbers, a silent `for`-loop wait, unchecked node lookups and an unguarded division in the tests: 13 comments in all. Change 0005 turns each of them into a rule that a tool checks wherever one can, and that the Claude review checks where none can. It then brings all existing code up to those rules without changing behaviour. The spec (merged in PR #18) fixes the rules:
- only `0`, `1` and `-1` may appear unnamed, and test-case arguments are allowed;
- waits go through `Wait.Until`;
- tests find nodes through a helper that fails loudly;
- every division is guarded;
- a value used by more than one test is one shared constant;
- logic in `src/Game` moves to `src/Core`;
- the review rules live in `docs/review-rules.md`.

The surveys of 14 Dec 2026 found the size of the work:
- about 950 unnamed literals in `tests/` and about 60 in `src/`;
- about 120 direct node lookups in tests;
- logic beyond glue in 8 of the 15 `src/Game` files;
- 3 divisions with no guard (`PartPicker.cs:280`, `TexturesTest.cs:115`, `ScalingTest.cs:64`);
- the helpers spread over `tests/Game/Wait.cs`, `BenchHelpers.cs` and `Frames/FrameHelpers.cs`, with no `Support/` folder yet.

## Approach

**Godot value types in Core.**
- `src/Core/PcShop.Core.csproj` references the `GodotSharp` package at 4.7.2. `tools/tests/godot_version_test.sh` checks that it, and `PcShop.csproj`'s `Godot.NET.Sdk/4.7.2`, match `GODOT_VERSION` in `tools/godot/version.env` (AC28).
- **PCS0005:** in `src/Core`, any symbol from the `Godot` namespace outside the allowlist is an error.
- `NoGodotReferenceTests` becomes `GodotAllowlistTests`. It reads Core's type references with `System.Reflection.Metadata` and fails on any Godot type outside the allowlist.
- New and moved Core types use Godot's vectors, `Aabb`, `Rect2`, `Basis` and `Color` directly, for positions, directions, boxes and colours (AC29). `RayBox` stays, because the C# `Aabb` has no ray test (only `IntersectsSegment`); it takes `Vector3` and `Aabb`.

**One in-repo Roslyn analyzer, `src/Analyzers/PcShop.Analyzers.csproj`** (netstandard2.0, built against Microsoft.CodeAnalysis.CSharp 4.x so the SDK 10.0.1xx compiler can load it). It has four rules, each an error by default:

| Rule | Flags | Exempt |
|---|---|---|
| PCS0001 magic number | any numeric literal | `0`, `1` and `-1` (the value, including `1.0f`); arguments of the test-case attributes `TestCase`, `InlineData`, `DataRow` and `TestCaseSource` (test-case data, R8, AC1c), and no other attribute: `[Timeout(30000)]` is flagged; `const` fields and locals; `static readonly` field initialisers; enum members. A plain local (`var x = 42;`) is **not** exempt (AC1). |
| PCS0002 raw wait | `ISceneRunner.AwaitMillis` | the call in `tests/Game/Support/Wait.cs`. The message names `Wait.Until` (R2, AC3). |
| PCS0003 direct lookup | `FindChild`, `FindChildren`, `GetNode`, `GetNode<T>`, `GetNodeOrNull`, `GetNodeOrNull<T>` and `GetNodesInGroup`, in files under `tests/` | the lookup helper `tests/Game/Support/Nodes.cs`. The message names the helper (R17, AC23). |
| PCS0004 undocumented helper | a non-private member without an XML doc comment in `tests/Game/Support/` | nothing (R5, AC7) |
| PCS0005 Godot outside the allowlist | any `Godot` namespace symbol in `src/Core` that is not one of the 16 allowlisted value types | nothing (R20, AC26, AC26a) |

**Build or adopt.** SonarAnalyzer's S109 is the widely used magic-number rule. It isn't used because it can't meet the spec:
- it never runs on `tests/Core`, because Sonar treats any project that references xUnit as a test project;
- it flags `[TestCase(3, 4)]`;
- it exempts constructor arguments, such as `new Vector2(4, 475)`;
- its exceptions can't be configured;
- its licence is now source-available.

BannedApiAnalyzers is the usual tool for banning APIs. It isn't used because its ban applies per project, and `src/Game` and `tests/Game` build as one project (`PcShop.csproj`). A test-only ban would therefore need a lowered severity on `src/Game`, which R15 forbids. The rule set is about 150 lines, tested with Microsoft.CodeAnalysis.Testing (MIT).

**Wiring.**
- `Directory.Build.props` adds the analyzer as `ProjectReference OutputItemType="Analyzer" ReferenceOutputAssembly="false"` to every project except the analyzer and its tests.
- `PcShop.csproj` adds `src/Analyzers/**` to its `Compile Remove`.
- `make lint` adds `dotnet build PcShop.sln --no-restore` after the format check, so analyzer errors fail lint as well as the build (R1, R3).
- The packages (Microsoft.CodeAnalysis.CSharp, Microsoft.CodeAnalysis.Analyzers, Microsoft.CodeAnalysis.CSharp.Analyzer.Testing, all MIT) are pinned and recorded in `src/Analyzers/README.md` with source URL, author and licence (R4).

**Rollout across milestones.** The rules are on from the first milestone. Interim `dotnet_diagnostic.PCS000n.severity = none` lines in `.editorconfig` cover only the folders not yet brought up to the rules. Each milestone removes its folders' lines, and the last milestone removes the rest. AC20's search proves no such line is left (approved by Kieron, 14 Dec 2026).

**Shared test support (`tests/Game/Support/`).**
- `Wait.cs` moves into it, unchanged in behaviour.
- New `Nodes.cs`: `Find<T>(Node root, string name)` and `FindAll<T>(root, pattern, atLeast = 1)`. Each throws `InvalidOperationException` naming the node, the type and the root it searched when the node is missing or of the wrong type (R17).
- `BenchHelpers` and `FrameHelpers` move into it and are documented.
- Shared constants live in one documented static class per theme: `TestFrames` (the 640×480 frame size, settle frames 2 and 3), `BenchPoints` (the empty-bench start (4, 475), degrees per pixel, the clamp-reaching drag of 400, the 200 presses to reach a zoom limit), `TestTimings` (the screw fall 600 ms, the shake 450 ms, the refit 400/900/1300 ms, `Hold(10)`) and `Tolerances` (the position epsilons 0.0001, 0.0005 and 0.001, `NearBlack`). A value used by one file stays a `const` in that file (R8, R19).

**R9: move logic from `src/Game` to `src/Core`,** with xUnit tests and no Godot types:
- CoverView: the press, drag and leg decisions go into `CoverState`/`CoverSequence`; the lift curve becomes `CoverSequence.Lift`; the shake becomes a new `CoverShake`; the 2D rail projection becomes `RailProjection`.
- PartPicker: the prime countdown becomes `PrimeCountdown`; the hover decision becomes `PartPicking.Resolve`; the nearest-hit `t` goes beside `RayBox`.
- Screwdriver: the press and hold state machine becomes `ScrewdriverState`.
- Hud: label placement becomes `LabelPlacement`.
- FpsBench: the median and slowest frame go into `FrameStats`; the phases and input timeline become `FpsScript`. It is a dev harness, but the rule covers all of `src/Game`.
- Bench: the case centre becomes a bounds helper; the hold fallback becomes `ScrewState.HoldOrDefault`.
- CameraRig: the pixel scaling and drag state go into `OrbitView`.
- ScrewView: the visibility rules go into `ScrewState`; immediate landing goes into `ScrewDrop`.

**R18: divisions.** `PartPicker.cs:280` (now in Core) handles a zero `LengthSquared`. `TexturesTest.cs:115` and `ScalingTest.cs:64` assert a non-zero divisor with a named reason. Every other divisor is a named constant or already guarded.

**Docs.**
- `docs/review-rules.md` holds:
  - the four conventions with examples: minimal `src/Game`; no magic numbers; SOLID as named smells (two reasons to change, a `switch` on type, an interface a caller half uses, a subclass that refuses its base's contract) with an example each; fail loudly;
  - guarded division and shared test constants;
  - severities: Important for a breach, Nit for style or naming;
  - the guardrail habit;
  - each new constant giving its reason;
  - the 13 PR #15 comments, each mapped to its rule or check.
- `CLAUDE.md` gets a Conventions section of at most 8 lines: a one-line purpose, pointers to `src/Analyzers` and `.editorconfig`, `tests/Game/Support/` and `docs/review-rules.md`, and the guardrail habit.

## Steps

`/sdlc-build` turns these into `build.md` milestones (about 6). Every step keeps `make lint` and the suites touched green. **Each milestone merges as its own PR** (decided by Kieron, 14 Dec 2026), so game work in parallel meets short conflict windows. Steps 1 and 2 land first, so the review applies `docs/review-rules.md` early. Each PR carries the interim `.editorconfig` lines still needed, and the last one removes them all (AC20).

1. **The analyzer and its tests.**
   - Files: `src/Analyzers/` (the project, PCS0001–PCS0004 and `README.md`), `tests/Analyzers/` (an xUnit project), `PcShop.sln`, `Directory.Build.props`, `PcShop.csproj` (`Compile Remove`) and `Makefile` (lint builds; `make coverage` also covers the analyzer at 90/80).
   - `.editorconfig` gets the interim `none` lines for every first-party folder.
2. **Support and docs.**
   - Move `Wait.cs`, `BenchHelpers.cs` and `FrameHelpers.cs` into `tests/Game/Support/` (Frames tests reference it).
   - Add `Nodes.cs` and the four constants classes, with XML docs; switch PCS0004 on for `Support/`.
   - Add in-engine tests: `tests/Game/Support/NodesTest.cs`, and `tests/Game/Support/WaitTest.cs` (new). In `WaitTest`, a condition already true returns at once; one that becomes true within the timeout returns; one that never becomes true throws a `TimeoutException` containing `what`.
   - Write `docs/review-rules.md` and the `CLAUDE.md` Conventions section.
   - Add `tools/tests/standards_probe.sh`, and run it from `make test-tools`.
3. **`src/Core` and `src/Game` (R8, R9, R18).**
   - Move the logic listed above into `src/Core`, with xUnit tests (`tests/Core/*Tests.cs` for each new or extended type), leaving `src/Game` as wiring.
   - Name the remaining literals in `src/` (for example `MillisPerSecond`, `SmoothstepA`, and the `view.closed` indexes as named fields).
   - Switch PCS0001 on for `src/`.
4. **`tests/Core` (R8).** Name the literals: per-file `const`s with reasons, and shared ones in a `tests/Core/TestValues.cs` where more than one file uses them. `[InlineData]` stays. Switch PCS0001 on for `tests/Core/`.
5. **`tests/Game` outside Frames (R6, R7, R8, R17, R19).**
   - `CameraTest` (all 8 PR #15 comments, line by line) and `CoverTest` (4 comments): every lookup through `Nodes`, every literal named or shared, waits through `Wait.Until` or named timing constants, no `!` on a lookup.
   - Then the other suites.
   - Switch PCS0001, PCS0002 and PCS0003 on for `tests/Game/`, Frames excepted.
   - Step 3 also: Core adds the `GodotSharp` reference; `GodotAllowlistTests` replaces `NoGodotReferenceTests`, with a fixture using all 16 types (AC26a); PCS0005 is on for `src/Core` from the start.
6. **`tests/Game/Frames` (R6, R8, R17, R18, R19).**
   - `LidOffFramesTest`'s wait uses named timeout and step constants; the other frame suites follow.
   - Remove every interim `.editorconfig` line.
   - Run `make check` and `make frames` through `heavy`.

## Verification

- **Definition of done:** Any code, Plugin or extension, Command or CLI
  - **Any code:**
    - the analyzer's rules are tested in xUnit, and the moved logic has xUnit tests that fail without it;
    - every first-party file is linted and formatted;
    - coverage doesn't go down: Core stays at or above its 100% lines and 97% branches, and the analyzer is at or above 90/80.
  - **Plugin or extension:** the analyzer is tested inside the real compiler. `standards_probe.sh` builds the four real projects with it loaded, as a developer does.
  - **Command or CLI:** the probe runs `make lint` and `dotnet build` as a user would, and checks the exit code and the rule named in the output, for both the failing and the passing case.
- **`tools/tests/standards_probe.sh`** (run by `make test-tools`, so by `make check` and CI). It writes probe files into a scratch copy of each project's folder, runs the command, checks the exit code and the rule id in the output, then removes the probe.

| AC | Check | Expected |
|---|---|---|
| AC1, AC1a | probe: `var x = 42;` in a file in each of `src/Core`, `src/Game`, `tests/Core` and `tests/Game` | `make lint` and `dotnet build <project>` exit non-zero, naming PCS0001; with the probe removed, both exit 0 |
| AC1b | probe: an unnamed `2` and `0.5` in each project | fails, naming PCS0001; `0`, `1` and `-1` build |
| AC1c | probe: `[TestCase(3, 4)]` in `tests/Game` and `[InlineData(3, 4)]` in `tests/Core`, then the same literals in a test body; a `tests/Analyzers` case and a probe for `[Timeout(30000)]` | the attributes pass lint; the body fails; `[Timeout(30000)]` fails, naming PCS0001 |
| AC2 | `tests/Analyzers` checks PCS0001's default severity is Error; the probe output shows `error PCS0001` | pass |
| AC3 | probe: `AwaitMillis` in a test file other than `Support/Wait.cs` | the build fails with PCS0002, naming `Wait.Until`; `Wait.cs` compiles |
| AC4, AC4a | `make lint` on a clean checkout of the branch, and the CI lint job; `git diff origin/main -- global.json` | exit 0; the diff is empty |
| AC5, AC5a | `dotnet build PcShop.csproj` and the Core projects; `grep` of `Directory.Build.props` for `TreatWarningsAsErrors`, `AnalysisLevel` `latest-recommended` and `EnforceCodeStyleInBuild`; the probe of AC1 shows the rule reported by the build | exit 0; all present |
| AC6 | `src/Analyzers/README.md` lists each package with URL, author and licence (all MIT) | read |
| AC7 | probe: a public member without docs in `Support/` | the build fails with PCS0004; `Support/` contains `Wait.Until` |
| AC8 | `make test-game FILTER=WaitTest` (at once, within the timeout, `TimeoutException` with `what`) | pass |
| AC9 | `grep` `LidOffFramesTest.cs` for `for` around `AwaitMillis`, and for literals in its wait; `make frames` | none; pass |
| AC10 | the `WaitTest` case with a condition that is never true; the lid-off wait calls `Wait.Until` | throws, naming the reason |
| AC11, AC11a | PCS0001 is on for `tests/Game` (lint clean); `make test-game FILTER=CameraTest` and `FILTER=CoverTest` | pass |
| AC12 | `make lint` with no interim lines | exit 0 |
| AC12a, AC24, AC29 | the Claude review of the code PR against `docs/review-rules.md` (the spec names the review as the check) | no findings |
| AC13 | the review, as above; `make coverage` runs the Core suite with no Godot binary on the path (`env -u GODOT -u GODOT_BIN`) | no findings; exit 0 |
| AC26 | probe: `Godot.Node`, then `Godot.GD`, in a `src/Core` file | `dotnet build` of PcShop.Core and `make lint` fail, naming PCS0005; `Godot.Vector3` builds |
| AC26a | probe: a `src/Core` file using each of the 16 types; `dotnet build` of PcShop.Core, then `dotnet test tests/Core --filter GodotAllowlistTests` | both exit 0 |
| AC27 | `GodotAllowlistTests` runs on PcShop.Core, and on `tests/Core/Fixtures/OutsideAllowlist` (a tiny fixture project that uses `Godot.Node`, built by the test project); `test ! -e tests/Core/NoGodotReferenceTests.cs` | passes on Core; fails on the fixture, naming `Node`; the file is gone |
| AC28 | `tools/tests/godot_version_test.sh` (in `make test-tools`); `grep -c 'GodotSharpEditor\|Godot.NET.Sdk' src/Core/PcShop.Core.csproj` | match; 0 |
| AC14 | `make coverage` | exit 0, at 90/80 or above |
| AC15, AC16, AC18, AC21 | read `docs/review-rules.md`: the four conventions with examples, SOLID smells, Important/Nit, the guardrail habit and the 13 comments; `git diff origin/main --stat -- .sdlc/` | all present; no `.sdlc/` change |
| AC17 | read the `CLAUDE.md` Conventions section: at most 8 lines, a one-line purpose, three pointers, no rule text | read |
| AC19 | `heavy make test` and `heavy make frames` | exit 0 |
| AC20, AC20a | `make check`; `grep -rn '#pragma warning disable\|SuppressMessage' src tests`; `grep -n 'severity *= *\(none\|silent\|suggestion\)' .editorconfig` | exit 0; no results, except CA1707, CA1861 and CA1822 under `[tests/**.cs]` (approved below) |
| AC22 | `make test-game FILTER=NodesTest` (present, missing, wrong type); `grep` `CameraTest.cs` for `Nodes.Find` of `BenchModel` | pass |
| AC23 | probe: `FindChild` in a test file; `grep -rnE '(FindChild|FindChildren|GetNode\w*|GetNodesInGroup)\([^)]*\)!' tests` | PCS0003, naming `Nodes`; no results |
| AC25 | `grep` of `tests/` for 640/480, (4, 475), 400, 200 and the epsilons outside `Support/` | none outside `Support/` |

## Risks

- **Approved suppressions (R15, AC20a):** the existing `[tests/**.cs]` relaxations CA1707 (underscores in test names, which read as sentences), CA1861 (constant arrays as test data) and CA1822 (test methods must be instance methods for the runners). Approved: Kieron, 14 Dec 2026. There are no others.
- **The analyzer's Roslyn version:** it must be built against a Microsoft.CodeAnalysis version no newer than the SDK's compiler (Roslyn 5.0 on 10.0.115), or every build fails with CS9057. It is pinned to 4.x, and the probe proves it loads locally and in CI.
- **Scope:** about 1,000 sites. Some literal namings are judgement calls, and the review checks each reason (AC12a). The milestones keep each commit reviewable.
- **Moving logic (R9)** could change behaviour in a way the in-engine suites don't notice. Each move keeps its in-engine test, and the frame suites run at the end (AC19).
- **`make lint` gets slower,** because it now builds the solution: about 20–40 s on the laptop.
- Architecture decision needed: build the coding-standards analyzer by hand rather than adopt SonarAnalyzer S109 and BannedApiAnalyzers (no ADR). Decided by Kieron on 14 Dec 2026: build it in-repo, because S109 can't meet R1/R8/AC1b/AC1c and the banned-API ban can't be limited to tests without a suppression. ADR 0001 isn't triggered by moving rules out of the Godot layer.
- Architecture decision needed: may `PcShop.Core` reference Godot's managed value types? (ADR 0001, trigger: "A plan adds a reference from `PcShop.Core` to Godot".) Decided by Kieron on 14 Dec 2026: yes, an allowlist only, enforced by PCS0005 and `GodotAllowlistTests`. ADR 0001 is amended in its own PR before this plan merges.
- **GodotSharp in Core ties Core to Godot's version:** a Godot upgrade bumps Core's package too, through the one pinned version in `version.env`.

## Descopes

None.
