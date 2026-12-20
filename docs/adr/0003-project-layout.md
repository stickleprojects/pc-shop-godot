# ADR 0003: the standard .NET project layout, in layers

## Status

accepted (Kieron Wray, 2026-12-20). The folders were amended the same day, before this record merged; approving the PR that adds it (change 0031, PR 1) accepts the amendment.

## Context

- One project, `PcShop.csproj` at the repository root, is both the game and the in-engine test suite, and audio code is scattered.
- The game and, later, a part workbench need to share what is drawn and what the player does.
- Kieron, 20 Dec 2026: set the final structure, make the smallest start so that new code goes in the right place, then migrate bit by bit, each change moving what it touches. "actually consider a domain model for the shared component/vs/game"; "Domain - business base classes and interfaces"; "Core - implementations and wiring".
- Kieron, 20 Dec 2026, on where files go: "expected is src contains all game code, tests contain all tests code (Regardless of ingame or outside of game), where its a tool it would have tool/mytoolname/src and tool/mytoolname/tests unless there is shared code which would be in /tests if shared with the game or /tool/tests if only shared with other tools".

## Decision

```
PcShop.sln
src/Domain/        business base classes and interfaces
src/Core/          implementations and wiring          -> Domain
src/Controller/    player's actions into changes       -> Domain, Core
src/Presentation/  shows the domain: views, look       -> Domain, Core
src/Analyzers/, tests/Core/, tests/Analyzers/          as before
src/Game/          the Godot game: project.godot, PcShop.csproj, scenes, assets, data, code
tests/InEngine/    its own project.godot and PcShop.Game.Tests.csproj -> the game
tools/<name>/src, tools/<name>/tests                  each tool; tools/tests shared between tools
```

- Dependencies point towards the domain. The hosts (`src/Game/`, later `src/Bench/`) only wire Godot input and scenes to the controller and presentation.
- In-engine tests are a project of their own that references the game (GdUnit4Net's multi-project setup, [MultiProjectSetup](https://github.com/godot-gdunit-labs/gdUnit4NetExamples/tree/master/Examples/Advanced/Setup/MultiProjectSetup)); nothing is hand-built.
- A namespace matches its folder, and each is grouped by area. `docs/project-structure.md` holds the areas and says where code goes.
- The migration is in steps: the structure and `tests/InEngine/`, then the game's root into `src/Game/`, then audio, then the remaining types into their namespaces. `src/Bench/` is planned and not created.

This adds layers to ADR 0001's "plain core under a thin Godot layer"; its rules for the core stand.

## Alternatives considered

- **Keep one project for the game and its tests:** every export depends on a configuration condition keeping test code out.
- **One shared library instead of domain, core, controller and presentation:** nothing would stop a rule depending on how it is drawn or driven.
- **Move everything at once:** every open branch would conflict.

## Consequences

- Until the move is complete, code is in both the old and the new places.
- `make test-game` starts Godot twice, once for each test project.
- The libraries are under the core's coverage floors.

## Revisit when

- A suite in `tests/InEngine/` cannot load and drive the game once its root is `src/Game/`, a folder that is not its sibling (change 0031's first spike gate).
- Change 0031's spike shows that the layout cannot export, or that a needed part of it does not work.
- A second host (`src/Bench/`) is planned: check that it needs nothing from the game project.
