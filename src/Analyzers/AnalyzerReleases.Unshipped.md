; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
PCS0001 | Standards | Error | Magic number: a numeric literal other than 0, 1 and -1 outside a named constant
PCS0002 | Standards | Error | Raw wait: ISceneRunner.AwaitMillis called outside tests/InEngine/Support/Wait.cs
PCS0003 | Standards | Error | Direct lookup: FindChild, GetNode and the like called in a test outside tests/InEngine/Support/Nodes.cs
PCS0004 | Standards | Error | Undocumented helper: a non-private member without an XML doc comment in tests/InEngine/Support/
PCS0005 | Standards | Error | Godot type outside the allowlist: any Godot symbol in src/Core other than the 16 allowlisted value types
