# Findings: what the spike showed

Godot 4.7.2 (.NET), gdUnit4.api 5.1.0-rc7 with test adapter 3.2.0, headless, 20 Dec 2026. The first checks used scratch projects that are not committed.

| Question | Result |
|---|---|
| Test project not a sibling of the game (`tests/InEngine/` and `src/Game/`) | Works: a suite loads the game's scene by `res://` and takes simulated input |
| A library referenced by both the game and the tests | Loads once |
| A `Node` subclass from a `Godot.NET.Sdk` library, added from code | `_Ready` runs |
| The same from a plain `Microsoft.NET.Sdk` library with GodotSharp | `_Ready` does not run |
| A thin `partial class X : LibraryNode` in the game, attached to a scene | Gets the library's behaviour |
| A scene naming a script outside `src/Game` | Godot fails to load it |
| Sound played and judged inside a GdUnit4Net test (`make audio`) | Works with a private PulseAudio null sink: `--display-driver headless --audio-driver PulseAudio`, no `xvfb` |

Of `audio_test.sh`'s process handling, GdUnit4Net replaces starting and stopping Godot, `xvfb-run` and the judge's own run; the script still starts the private PulseAudio server and calls `dotnet test`. A vstest `TestSessionTimeout` stands in for the old hung-Godot self-test; that it kills a hung Godot has not been checked. Each headless run went through `~/.local/bin/heavy`, and none used the host audio device.

Not tried: autoloads, the input map, `[Export]` and signals on library nodes, and the editor.
