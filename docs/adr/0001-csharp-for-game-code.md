# ADR 0001: C# for all game code, desktop first

## Status

accepted (Kieron Wray, 2026-12-13); amended 2026-12-14: the core may use Godot's managed value types (see *Amendment 1*)

## Context

- The project was set up with GDScript, gdUnit4 and gdtoolkit (the skeleton commit), but no game code has been written yet. Change 0001 (the bench and the cover) is the first.
- **Tests and coverage were slow.** In Kieron's experience, gdUnit4 and coverage were very slow to run. The spellbound3d project, which uses the same stack, reported on 13 Dec 2026:
  - `make test` takes about 4 minutes for about 900 cases, and 6.5 minutes on a busy laptop. It was 75 s at 499 cases.
  - Most of the time is Godot starting up and scenes being built: about 8 s for `--import`, and about 1.3 s for each scene test that starts `Main`.
  - Tests that wait on real frames go flaky under load.
  - It has spent about ten changes on test speed.
  - It has no real GDScript line coverage: gdUnit4-coverage is an early beta with a 20-file cap and a closed-source patched Godot binary.
- **A spike on 13 Dec 2026** (Godot 4.7.2 .NET, the laptop's .NET 10 SDK) measured C#:
  - 200 xUnit tests ran in 0.3–0.4 s of test time. A full `dotnet test` took 4.5 s, 6.5 s with coverlet line and branch coverage, and 6.8 s for an edit, rebuild and test.
  - A C# hello world exported for Linux: it ran, printed from C#, started in 1.3 s, and was 147 MB with the .NET runtime.
  - **Web export of C# is refused** by the 4.7.2 editor: "Exporting to Web is currently not supported in Godot 4 when using C#/.NET." The .NET export templates contain no web templates.
- **Platforms:** Linux and Windows desktop, with Android wanted later. In Godot 4.7, C# on Android is experimental (Godot's C# platform-support docs, as checked by spellbound3d on 8 Nov 2026), and iOS is experimental and exports only from macOS.
- The game's logic is heavy and rule-based: an electrical and logical fault model, POST codes, IRQ and DMA conflicts, jumpers, screws and connectors (README, *Gameplay*). Most of it can live outside the scene tree.

## Decision

All game code is written in C# with the Godot .NET build, desktop first:

- **The core** (`PcShop.Core`) is a plain C# library that never needs the engine running. Its only Godot reference is the `GodotSharp` package, for the allowlisted managed value types (*Amendment 1*). It holds the rules, state and maths: the fault model, the screws and cover, the camera limits and so on. It is tested with `dotnet test` and xUnit, with line and branch coverage from coverlet.
- **The Godot layer** (scenes, nodes, input, rendering) is a thin C# layer over the core. It has a small number of in-engine tests for what only the engine can show, such as input through the scene and rendered frames.
- **Android is accepted as a risk, not a target for now.** The core uses only Godot's managed value types, which ship with Godot on every platform and need no engine, so a port stays possible (*Amendment 1*).
- There's no web build.

## Alternatives considered

- **GDScript, with spellbound3d's lessons from day one** (plain logic classes, `--fixed-fps 60`, frame-based waits, parallel runs): fully supported on Android and the web. Rejected because every test still needs a Godot process, test time grows with the game, and there's no real coverage. The web build it would allow isn't needed.
- **A C# core with GDScript on top:** it still needs the .NET build, so it carries the same Android and web limits, and it adds a second language and toolchain.
- **C# with all tests run inside Godot** (GdUnit4Net): real coverage, but most tests would still pay Godot's start-up cost.

## Consequences

- **Easier:**
  - fast unit tests with real coverage;
  - a real type system, a compiler, analysers and reliable refactoring;
  - mature libraries for anything the core needs (serialisation, collections, testing).
- **Harder:**
  - The Godot .NET build is needed locally and in CI, along with the .NET SDK. There's a compile step.
  - Exports are bigger (the .NET runtime, about 75 MB on Linux).
  - No web export.
  - Android is experimental until Godot says otherwise.
  - Godot's examples are mostly GDScript.
- **We maintain:**
  - the solution and project files;
  - the analyser and formatting settings (`dotnet format`, `.editorconfig`);
  - the rule that `PcShop.Core` uses only the allowlisted Godot value types, checked by an analyzer rule and a test (*Amendment 1*).
- **Change 0001 switches the stack** in its first build milestone: the Godot .NET build in CI, xUnit and coverlet, gdUnit4 and gdtoolkit removed, and the Makefile, CLAUDE.md and README updated. Its spec's GDScript wording is amended to C#.

## Revisit when

- A plan needs a web build of the game.
- A plan targets Android or iOS for release, or Godot's C# platform-support docs stop marking Android as experimental.
- A plan adds a Godot type to the core's allowlist, or any other reference from `PcShop.Core` to Godot, or puts game rules in the Godot layer instead of the core.
- A Godot upgrade makes an allowlisted value type call into the engine (the allowlist's tests fail outside it).
- `make test` takes longer than 2 minutes on the laptop or in CI.

## Amendment 1: Godot value types in the core (2026-12-14)

**Context.** Planning change 0005 (coding standards), which moves the logic left in `src/Game` into the core, showed a cost of the no-Godot rule. Every vector, box and colour crosses the boundary between the layers as loose floats, and the core rebuilds what Godot already provides (`RayBox`, and the bounds and rail maths). Godot 4's C# maths types are written entirely in managed C# in `GodotSharp.dll`, with no call into the engine.

**Spike (14 Dec 2026, Godot 4.7.2).** A plain xUnit project referencing the `GodotSharp` 4.7.2 NuGet package, with no engine running, used each of these:
- `Vector2`, `Vector3`, `Basis`, `Transform3D`, `Quaternion`, `Aabb`, `Rect2` and `Plane`;
- `Color` (including `Lerp` and `FromHtml`), `Colors` and `Mathf`;
- `ToString`.

All 12 tests passed in 0.2 s, and coverlet measured the code (100% lines and branches). One gap: the C# `Aabb` has no ray test, only `IntersectsSegment`, so the core keeps its own ray test where it needs one.

**Decision.** `PcShop.Core` may reference the `GodotSharp` package, at Godot's pinned version (`tools/godot/version.env`), and use only these types: `Vector2`, `Vector2I`, `Vector3`, `Vector3I`, `Vector4`, `Basis`, `Quaternion`, `Transform2D`, `Transform3D`, `Aabb`, `Rect2`, `Rect2I`, `Plane`, `Color`, `Colors` and `Mathf`. Everything else in the `Godot` namespace stays out of the core:
- `Node`, `StringName`, `NodePath`, `Variant`, `GD` and resources need the engine and fail at run time outside it;
- `GodotSharpEditor` is never referenced.

**Enforced by** an analyzer rule that fails the build on any other `Godot` symbol in `src/Core`, and by a test (replacing `NoGodotReferenceTests`) that reads the core's type references and fails on any Godot type outside the allowlist. Both arrive with change 0005.

**Consequences.**
- **Easier:** the layers share one set of vector, box and colour types, with no conversion at the boundary; the core reuses Godot's maths instead of rebuilding it.
- **Harder:** the core's package version moves with every Godot upgrade.
- **Unchanged:**
  - the core's tests still run without Godot, at plain xUnit speed and with real coverage;
  - an Android port is no harder, because these types ship with Godot on every platform.

**Alternatives considered.**
- **Keep the rule, using `System.Numerics`:** it has no `Aabb`, `Rect2`, `Basis` or `Color`, so the core would still hand-build those and convert at the boundary.
- **Keep the rule as it was:** loose floats across the boundary, and hand-built maths in the core.
