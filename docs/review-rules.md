# Review rules

The project's own rules for the automated review (`.sdlc/REVIEW.md`, pass 6 reads this file). They are the coding standards of change 0005: each one is checked by a tool where a tool can check it (the analyzer in `src/Analyzers`, `.editorconfig`, `make lint`), and by the review where none can. The engineer decides each finding unless it says otherwise.

## Severity

- **Important:** a breach of any rule below: a magic number, logic in `src/Game` that belongs in `src/Core`, a SOLID smell, a silent timeout or wait, an unchecked lookup, an unguarded division, a test value repeated instead of shared, a suppression nobody approved, hand-built code a library or the production code already provides, a claim made to avoid work with no evidence.
- **Nit:** pure style or naming: a constant whose name is vague but whose reason is given, a comment that could be shorter, the order of members.

## 1. Minimal code in `src/Game`

`src/Game` wires nodes, input and drawing to `src/Core`. A decision, a state machine, or arithmetic beyond simple glue belongs in `src/Core` (or `src/Controller` or `src/Presentation`, rule 13), with an xUnit test and no engine.

- `src/Domain` and `src/Core` may use only Godot's value types (`Vector2`, `Vector2I`, `Vector3`, `Vector3I`, `Vector4`, `Basis`, `Quaternion`, `Transform2D`, `Transform3D`, `Aabb`, `Rect2`, `Rect2I`, `Plane`, `Color`, `Colors`, `Mathf`; PCS0005 and `GodotAllowlistTests` check it). Core code that takes or returns a position, direction, box or colour uses them, not loose floats.
- Breach: Important.
- Example. This is a decision in a node, so it moves to Core:

  ```csharp
  // src/Game/Display/Hud.cs
  var x = target.X > Width / 2 ? target.X - labelWidth : target.X; // which side the label goes on
  ```

  Right: `LabelPlacement.Place(target, labelSize, frame)` in `src/Core`, tested; the Hud passes the result to the label.

## 2. No magic numbers

Only `0`, `1` and `-1` appear unnamed. Every other number is a named constant whose name or a comment says why it is that value. PCS0001 flags the rest in every project (an error, so `make lint` and the build fail). Test-case arguments (`[TestCase(3, 4)]`, `[InlineData]`, `[DataRow]`) are test data, and pass.

- A value used in one file is a `const` there. A value used by more than one test file is one shared constant in `tests/InEngine/Support/` (see Shared test constants). It moves to config only when a change needs it tunable.
- Each new constant gives its reason, in its name or a comment. `const int Frames = 2;` with no reason is Important: say why 2. A reason given but a vague name is a Nit.
- A constant's name and comment say what the value means, never the number itself, so a change of value never makes them wrong. `Tenths = 10`, `FourTenths = 4`, `EightMs = 0.008`, `TwoFrames = 2` and a comment such as "one 60 fps frame" or "0.6 s is half of 1.2 s" restate the number: Important. Name the role (`EarlyShare`, `MidTrip`, `SecondsPerFrame`), and compute an expected value from the constants it follows from, not as a second literal. Where the number is the meaning (the middle of a symmetric ease), name the meaning, not the fraction. Decided by Kieron, 14 Dec 2026, on PR #34.
- No formulae disguised as constants. A constant holds an input that the code or test chooses; a value that follows from other values is computed from them where it is used. `FramesInWindow = 40`, `FullWindowFps = 80` and `FrameMsInWindow = 12.5`, each worked out by hand from the frame time and the window, are Important: keep the inputs, compute the rest (`var expectedFps = framesInWindow / FpsCounter.Interval;`), and use the production code's own constant rather than a copy of its value. Decided by Kieron, 14 Dec 2026, on PR #34.
- **Naming a literal PCS0001 flags: decide what the number is before you name it.** Renaming it in place (`2` becomes `Two`, `0.016` becomes `FrameSeconds` with "one 60 fps frame") silences the rule and keeps the problem. Ask in this order:
  1. *Is it the production code's value?* (a drag scale, a duration, a limit) Use the production constant, made `internal` or `public` if it has to be. A test that copies the value goes on passing after the code changes. Important.
  2. *Does it follow from other values?* (an expected fps, a distance after a zoom, half the travel time) Compute it where it is used, from those values.
  3. *Is it the test's free choice?* (a step, a drag, a sample time) Name its role, and where it matters, define it from what it must relate to: `Limit + Margin` for "just over the limit", `TravelSeconds * EarlyShare` for "early in the travel". It then stays on the right side when the limit changes.
  4. *Is it a tolerance?* Use the shared one for its kind (`Tolerances`, `TestValues`), whose comment says why it is that size.
- **A comment says why, never the sum.** A comment that repeats numbers from the code or does arithmetic ("6 along a 2-long direction is 3", "the box spans -1 to 1", "a ruler 100 pixels long is 1000 pixels a metre") goes stale when a value changes: say what the value is for, and let the code compute the rest. Important.
- Example. Wrong: `await runner.SimulateFrames(2);`. Right: `await runner.SimulateFrames(TestFrames.SettleFrames);`, where `TestFrames.SettleFrames` says input is handled at the start of a frame and the node reacts in the next.

## 3. SOLID, as named smells

Raise one when you see it in the diff. Each is Important.

- **Two reasons to change.** A class that parses and draws, or decides and renders. Example: `CoverView` working out the lift curve and also moving the node; the curve is `CoverSequence.Lift` in Core, the node only applies it.
- **A `switch` on type.** `switch (node) { case Screw: ...; case Cover: ... }` where a method on each type, or data, would do. Adding a kind means editing the switch.
- **An interface a caller half uses.** A caller that takes `IBench` for one method, so a test must fake ten. Take the one method, or a smaller interface.
- **A subclass that refuses its base's contract.** An override that throws `NotSupportedException`, does nothing, or narrows what the base accepts. The type should not extend that base.
- **A dependency made inside.** A class that calls `new` on its collaborator, or reaches a global, so the test cannot give it another.

## 4. Fail loudly

A failure names itself. Nothing carries on after something went wrong.

- **Waits.** A wait ends in an exception that names what was waited for. Tests wait only through `Wait.Until(runner, done, timeout, what)` (`tests/InEngine/Support/Wait.cs`): never `AwaitMillis` in a polling loop, never a `for` doing a `while`'s job, never a timeout that just falls through. PCS0002 bans `AwaitMillis` outside `Wait.cs`. A wait waits for the event itself (the screw is counted, the shake has ended), not for a fixed time. Its timeout comes from the game's own duration through `TestTimings.Beyond(seconds)`, which adds the one shared `TestTimings.Slack`. A fixed wait stays only where there is nothing to observe, and is computed the same way.
- **Lookups.** A test finds a node through `Nodes.Find<T>`, `Nodes.FindAll<T>` or `Nodes.InGroup<T>` (`tests/InEngine/Support/Nodes.cs`), which throw naming the node, the type and where they looked. `FindChild`, `GetNode` and `GetNodesInGroup` in a test are banned (PCS0003). The null-forgiving `!` on a lookup's result, and a cast of an unchecked lookup, are breaches too. PCS0003 also catches the `!` after any call in a test whose declared return type is a nullable `Godot.Node` type (`ScrewView.Of(x)!`, `GetNodeOrNull<T>(p)!`); the screw views have `Nodes.ScrewViewOf` and `Nodes.ScrewViewOfHole`. A cast of an unchecked lookup is left to the review.
- **Silent defaults.** A `catch` that swallows, a `?? default` that hides a missing required value, a result nobody checks. Report it where the failure would otherwise be invisible.

## 5. Guarded division

Every division whose divisor could be zero either handles the zero case, asserts it is not zero with a named reason, or has a comment saying why it cannot be zero. A divisor that is a named non-zero constant needs nothing. Breach: Important.

- Example. Wrong: `var scale = expected / actual;`. Right: `AssertThat(actual).IsGreater(0.0).OverrideFailureMessage("the capture has no extent")` before it, or `actual > 0 ? expected / actual : 0`.

## 6. Shared test constants

A value that more than one test file uses (the camera drag distance, the frame-settle count, a comparison epsilon, a wait) is one named constant in `tests/InEngine/Support/`, in the class for its theme:

- `TestFrames`: the frame size the tests capture at, the settle and capture frame counts.
- `BenchPoints`: the empty-bench start point, the clamp-reaching drag, the zoom-limit presses.
- `TestTimings`: only what the tests own: how often `Wait.Until` polls, the `Slack` for headless and CI frame jitter, and `Beyond(seconds)`.
- `Tolerances`: the position epsilons and what counts as near black.

A second definition of the same value, under another name or in another file, is Important. So is a copy of a value the game already holds: a production constant (a drag scale, a fall's duration) is used through that constant, and a setting (a hold time) is read from the settings the game reads, never copied into a test constant. Decided by Kieron, 14 Dec 2026. A value used by one file stays a `const` there.

## 7. Suppressions

None, unless the plan lists it with its reason and the product owner approves it. `#pragma warning disable`, `[SuppressMessage]` and a severity lowered in `.editorconfig` for first-party code are Important findings. The approved ones are CA1707, CA1861 and CA1822 under `[tests/**.cs]` (approved by Kieron, 14 Dec 2026).

## 8. The guardrail habit

When a review finds a pattern, its fix comes with a lint or analyzer rule where one is possible, so the next one fails the build instead of waiting for a reviewer. Say in the finding which rule would catch it. If none is possible, add the rule to this file.

### Checks that read source text

A check that searches the sources walks the folders (`tests/Core/SourceWalk.cs`: every `.cs` under `src/` and `tools/*/src`), never a hand-kept list of files, so a new file is searched with nothing edited; files that may hold the pattern are exempted by name, with the reason. Each takes a root, so a test shows it finds a new file in a made-up tree (change 0034). A new list of files to search is Important. The checks:

- No source but the faults' own, the card and the job data's reader knows a concrete card fault (`CardFaultTests`).
- Nothing reads a part's power figures but the classes that hold, check or report them (`PartPowerTests`).
- No rule of the machine check is written outside `src/Core` (`DocumentedMachineCheckTests`).
- The bench compares no size, slot or power figure of its own (`PartBenchHasNoRulesTests`).
- No code under `src/` writes a number the case model holds (`NoLiteralsTests`).

## 9. In-engine tests are fast and do not repeat the core

Decided in change 0021-test-speed (issue #86); `make test` has to stay inside the limit in `tests/time_limits.json` (about 2 minutes in CI).

- **An in-engine test (`tests/InEngine`) does not repeat a rule the core tests already prove.** A rule (a refusal, a state change, a count, a message) is tested once, in `tests/Core`, with no engine. The in-engine test shows only what the engine adds: that the node shows it, that the mouse or key reaches it, that the scene is wired. A second assertion of the same rule in engine is Important; the fix is to delete it and name the core test (`changes/0021-test-speed/repeats.md` shows how a repeat is recorded).
- **A test starts at the state it checks.** It uses a `StartAt.*` helper (`tests/InEngine/Support/`), not the mouse playthrough that leads there. Only the suites listed in `changes/0021-test-speed/start-states.md`, the four mouse tests (screw hold, cover shake, card drag, power switch delay) and `tests/InEngine/FirstJob` play to a state; `tools/tests/start_states_test.sh` fails when another suite does.
- **A test runs at the fast clock** (`TestClock.Fast`) unless it measures a real duration; those are on `tests/InEngine/kept_at_normal_clock.txt` and call `TestClock.AssertNormal()`. A wait on the game's seconds is `Wait.ForGameSeconds`, which the clock scales; a wait on a real `Stopwatch` for game time is Important.
- **A time limit is written once**, in `tests/time_limits.json`, with its date, the measured time it came from and the reason; a new limit is a new entry, and the old ones stay. A limit written anywhere else is Important (`tools/tests/time_limits_test.sh` fails on it).

## 10. Tests come from the spec; assumptions are listed

Decided in ADR 0002 (`docs/adr/0002-tests-from-the-spec.md`). There is no house style for the shape of a test beyond rules 2 and 9: no required layout, naming pattern, Arrange/Act/Assert, one-observation rule or assertion library.

- **Scenarios come from the spec and from what the caller needs.** "The spec says, so ...": the PR quotes the spec line (or the requirement) beside the scenario. Kieron does not need to check these; the reviewer checks that the quoted line really says it. A quote that does not support its scenario: Important.
- **Anything the spec does not say is an assumption.** Both "the spec says X, therefore it means Y" and "the spec is silent, so I did Z" are listed in the PR body under `## Assumptions`: the assumption, the line it was drawn from (or "spec silent"), and what the code does. None: say "none". Kieron confirms or corrects each, and a confirmed one goes into the spec. An assumption not listed, including behaviour under test that no spec line supports: Important.
- **Each branch has a reason, tested on both sides.** A branch with no reason anyone can state is dead code or a missing requirement: report it, do not write a test to match it.
- **Bad input fails loudly.** A caller's mistake (null, out of range, not a number) throws; a state the player can reach is a returned refusal.
- **A test is seen to fail before it passes**, and a test that no plausible fault would fail is not written.
- **Mutation testing (Stryker.NET) is optional**, for a class where a wrong answer would be costly. It is not a gate.

## 11. The parts model is heading towards the hardware's shape

Decided in ADR 0004 (`docs/adr/0004-parts-model-follows-the-hardware.md`). New and changed code must not make that migration harder; existing code is not a finding until a change touches it.

- A new `switch` or `if` on a kind of part, outside the place that creates it: Important.
- A part's power-on or fault behaviour written on the machine, a slot or the Godot layer: Important.
- A member only one kind of part could answer, added to a type all kinds share: Important.
- An interface or base class for a connection nothing uses yet: Nit.

## 12. Write it only where it adds value

Decided in ADR 0006 (`docs/adr/0006-build-only-what-adds-value.md`). Kieron, 20 Dec 2026: "for every line of code we write, we have to test it and we have to train someone else to find and udnersatnd it, and that goes against the value of writing it ourselves".

Ours to write: the game's model and rules, and the thin glue that shows them. Before writing anything else, take the first that works: don't need it; the production code already does it (use it, and see it is tested); the .NET BCL, Godot's API or Python's standard library; a well-known package; write it ourselves.

- Code that does by hand what the production code, the BCL, Godot or the standard library already does (a parser, serialiser, argument loop, file format): Important. So is a test that re-implements production logic where it could call it; a deliberately independent check says so in a comment.
- Building by hand what a package does, with no **Build or adopt** line naming the candidates and why each was not taken: Important.
- A claim used to justify not doing or not changing something ("already tested", "the library cannot", "too heavy") with no file and line, commit, link or measurement: Important, in code comments, plans, PR bodies and replies alike.
- Data newly read from or written to a file without a typed config record of its own in `src/Core/Config/`, or a config record used as the runtime model: Important.
- A new package without a stated reason, a pinned version, a licence that allows its use (MIT, Apache-2.0, BSD, MS-PL), a release within the last two years, and a note of what it brings and adds to the export: Important. A package in `src/Core` or `src/Domain` also needs an ADR amendment naming it, and must run with no engine on every target.
- A plan whose **Build or adopt** line writes something ourselves, with no tech lead verdict on that line: Important. To get one, call a subagent (model `opus`) told to follow `docs/tech-lead.md` on the plan.

Existing code is not a finding until a change touches it; `changes/0035-adopt-before-build/impact.md` lists it.

## 13. Code goes where the structure document says

Decided in ADR 0003 (`docs/adr/0003-project-layout.md`); the folders, layers and namespaces are in `docs/project-structure.md`.

- A new file outside the folder the document names for it: Important.
- A reference or a `using` against the layers' direction: Important.
- A file the change edits that could move to its area by a plain move (folder, namespace and `using` lines only), left where it was with no reason given: Nit.

## 14. Interactions are proven and tried

Decided by Kieron, 21 Dec 2026, after the 0038 cables playthrough found ten faults; the rows are in `docs/definition-of-done.md`.

- **An interaction the change adds** (click, drag, drop, plug, unplug, replug, a refusal shown) **with no in-engine test through the real mouse input:** Important. A formula or rule needs only its core test, so a mouse test for it is a repeat (rule 9).
- **A PR or milestone report that does not list each interaction with the test that proves it:** Important. The developer has also run the feature before handing it back, and says how.

## The 13 comments of PR #15

Every comment on PR #15 maps to a rule, a tool check or a review check.

| Comment | Said | Covered by |
|---|---|---|
| `LidOffFramesTest.cs:110` | hard-coded 200, a `for` doing a `while`'s job, silent on timeout | Rule 4 (Waits): `Wait.Until`; PCS0001 for the 200; PCS0002 for `AwaitMillis` |
| `CameraTest.cs:106` | a missing `BenchModel` would give a poor error | Rule 4 (Lookups): `Nodes.Find<T>`; PCS0003 |
| `CameraTest.cs:107` | might this be null, and how would we know | Rule 4 (Lookups): no `!`; `Nodes.Find<T>` throws |
| `CameraTest.cs:113` | the 400: config or const, and should other tests use it | Rule 2, Rule 6: `BenchPoints.ClampDrag` |
| `CameraTest.cs:116` | the 2 frames | Rule 2, Rule 6: `TestFrames.SettleFrames` |
| `CameraTest.cs:117` | the 32 | Rule 2: PCS0001; a named constant with its reason |
| `CameraTest.cs:119` | suspicious magic numbers | Rule 2: PCS0001 |
| `CameraTest.cs:128` | what avoids a divide by zero | Rule 5: guarded division |
| `CoverTest.cs:88` | replace 200 with the wait helper | Rule 4 (Waits): `Wait.Until`; PCS0002 |
| `CoverTest.cs:99` | magic number 2 | Rule 2, Rule 6: `TestFrames.SettleFrames`; PCS0001 |
| `CoverTest.cs:220` and `CoverTest.cs:331` | the epsilons | Rule 6: `Tolerances`; PCS0001 |
| `CoverTest.cs:345` | the 1.0 | Rule 2: PCS0001 (a named constant); `1.0` itself is exempt, so the review checks a real tuning value is not hiding as `1.0f` |

That is 13 comments: `LidOffFramesTest.cs:110`, the six `CameraTest.cs` lines 106, 107, 113, 116, 117 and 119, the one at 128, and the five `CoverTest.cs` lines 88, 99, 220, 331 and 345.
