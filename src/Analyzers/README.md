# PcShop.Analyzers

The coding-standards analyzer (change 0005): one in-repo Roslyn analyzer, loaded into every project but its own and its tests by `Directory.Build.props`. Every rule is an error by default, so a breach fails the build, `make lint` and CI. Its tests are in `tests/Analyzers` (xUnit and Microsoft.CodeAnalysis.Testing, at 90% lines and 80% branches).

| Rule | Flags | Exempt |
|---|---|---|
| PCS0001 magic number | a numeric literal other than 0, 1 and -1 | the arguments of `TestCase`, `InlineData`, `DataRow` and `TestCaseSource`; `const` fields and locals; `static readonly` field initialisers; enum members |
| PCS0002 raw wait | `ISceneRunner.AwaitMillis` | the call in `tests/Game/Support/Wait.cs`; the message names `Wait.Until` |
| PCS0003 direct lookup | `FindChild`, `FindChildren`, `GetNode`, `GetNodeOrNull` and `GetNodesInGroup` of the `Godot` namespace, and GdUnit4's `ISceneRunner.FindChild` (its only node lookup), called in a file under `tests/` or `game.tests/`; and the null-forgiving `!` applied to a call (parentheses ignored) whose declared return type is a nullable reference type deriving from `Godot.Node` (`ScrewView.Of(x)!`, `GetNodeOrNull<T>(p)!`), whatever the method's name | `tests/Game/Support/Nodes.cs`; a `!` after one of the lookups above is reported once, as the lookup; the message names `Nodes.Find` |
| PCS0004 undocumented helper | a non-private member without an XML doc comment in `tests/Game/Support/` or `game.tests/Support/` | nothing |
| PCS0005 Godot outside the allowlist | any `Godot` symbol in `src/Domain` or `src/Core` other than the 16 value types of ADR 0001, Amendment 1 | nothing |

Rules find their folders by file path (`src/Domain/`, `src/Core/`, `tests/`, `tests/Game/Support/`, `game.tests/`), so a checkout must not itself live in a folder named `tests`.

Every rule is on in every folder it applies to: `.editorconfig` lowers no PCS rule. The only lowered severities are the three test relaxations under `[{tests,game.tests}/**.cs]` (CA1707, CA1861 and CA1822), approved in change 0005's plan.

## Why not an existing analyzer

SonarAnalyzer's S109 (magic numbers) never runs on `tests/Core`, flags `[TestCase(3, 4)]`, exempts constructor arguments and cannot be configured; its licence is now source-available. BannedApiAnalyzers bans per project, and `src/Game` and `tests/Game` build as one project, so a test-only ban would need a lowered severity on `src/Game`. Decided by Kieron, 14 Dec 2026 (plan.md of change 0005).

## Packages

Build-time only; none ships in the game. Versions are pinned in the project files.

| Package | Version | Used by | Source | Author | Licence |
|---|---|---|---|---|---|
| Microsoft.CodeAnalysis.CSharp | 4.14.0 | `src/Analyzers` | https://github.com/dotnet/roslyn | Microsoft | MIT |
| Microsoft.CodeAnalysis.Analyzers | 3.11.0 | `src/Analyzers` | https://github.com/dotnet/roslyn-analyzers | Microsoft | MIT |
| Microsoft.CodeAnalysis.CSharp.Analyzer.Testing | 1.1.2 | `tests/Analyzers` | https://github.com/dotnet/roslyn-sdk | Microsoft | MIT |
| Microsoft.CodeAnalysis.CSharp.Workspaces | 4.14.0 | `tests/Analyzers` | https://github.com/dotnet/roslyn | Microsoft | MIT |
| GodotSharp | 4.7.2 | `src/Core` | https://github.com/godotengine/godot/tree/master/modules/mono/glue/GodotSharp/GodotSharp | Godot Engine contributors | MIT |

Microsoft.CodeAnalysis.CSharp is pinned to 4.x: the compiler in the pinned SDK is Roslyn 5.0, which loads a 4.x analyzer, while an analyzer built against a newer Roslyn fails every build with CS9057. Microsoft.CodeAnalysis.CSharp.Workspaces is pinned because the testing package otherwise pulls in a 1.0 Roslyn. GodotSharp's version is Godot's, the one in `tools/godot/version.env` (`tools/tests/godot_version_test.sh` checks it).
