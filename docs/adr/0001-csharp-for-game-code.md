# ADR 0001: C# for all game code, desktop first

## Status

accepted (Kieron Wray, 2026-12-13)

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

- **The core** (`PcShop.Core`) is a plain C# library with no reference to Godot. It holds the rules, state and maths: the fault model, the screws and cover, the camera limits and so on. It is tested with `dotnet test` and xUnit, with line and branch coverage from coverlet.
- **The Godot layer** (scenes, nodes, input, rendering) is a thin C# layer over the core. It has a small number of in-engine tests for what only the engine can show, such as input through the scene and rendered frames.
- **Android is accepted as a risk, not a target for now.** Keeping Godot types out of the core keeps a port possible.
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
  - the rule that `PcShop.Core` never references Godot, checked by a test.
- **Change 0001 switches the stack** in its first build milestone: the Godot .NET build in CI, xUnit and coverlet, gdUnit4 and gdtoolkit removed, and the Makefile, CLAUDE.md and README updated. Its spec's GDScript wording is amended to C#.

## Revisit when

- A plan needs a web build of the game.
- A plan targets Android or iOS for release, or Godot's C# platform-support docs stop marking Android as experimental.
- A plan adds a reference from `PcShop.Core` to Godot, or puts game rules in the Godot layer instead of the core.
- `make test` takes longer than 2 minutes on the laptop or in CI.
