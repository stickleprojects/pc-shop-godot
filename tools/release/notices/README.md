# Third-party notices shipped in the release zips

Godot Engine 4.7.2-stable is inside every exported build, so its licence and its third-party notices go in each zip's `NOTICES.txt`.

- `LICENSE.txt`: https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/LICENSE.txt (Godot's MIT licence and copyright line).
- `COPYRIGHT.txt`: https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/COPYRIGHT.txt (the third-party components and their licences).
- Both are the files of the `4.7.2-stable` tag of https://github.com/godotengine/godot, unchanged. When `GODOT_VERSION` in `tools/godot/version.env` moves, fetch them again from the new tag.

The .NET runtime's own `LICENSE.TXT` and `ThirdPartyNotices.TXT` are added at package time (from the SDK's dotnet root), not kept here, because the self-contained runtime ships in the zip.
