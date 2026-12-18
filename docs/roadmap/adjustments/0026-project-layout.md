# Adjustment 0026: The .NET project layout joins M3

Status: accepted
Milestones: M3
Changes: scope
Intent: [0031-project-layout](../../../changes/0031-project-layout/)

## What changes

M3 (Inside the machine) takes 0031-project-layout, process tooling: first a spike outside the pc-shop code that proves a standard .NET layout for a Godot game (the in-engine tests in their own project, audio in its own namespace folder, GdUnit4Net running Godot for the audio test), then the migration. M3's goal and exit criteria don't change.

## Why

On 18 Dec 2026 Kieron found that `make audio` runs on PRs that change no audio, and that the projects behind it are laid out in a way no .NET developer would expect: the game project is also the in-engine test suite, and `make audio` builds two projects and manages Godot by hand. The layout was thought to be forced by Godot and GdUnit4Net; GdUnit4Net 5.1.0-rc7 shows it is not. A clearer layout lets CI run the audio check only when audio changes.
