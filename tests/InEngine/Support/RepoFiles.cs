using System.IO;
using Godot;

namespace PcShop.Tests.Support;

/// <summary>
/// Files of the repository that are not in this test project's <c>res://</c> (the documents, the tools, the reports folder, the game's own
/// project folder). The game's files are mounted into <c>res://</c> from a resource pack, so they have no path on disk there.
/// </summary>
public static class RepoFiles
{
    // The test project is tests/InEngine, two folders below the repository's root.
    private const string RootFromProject = "../..";

    /// <summary>The path on disk of <paramref name="relative"/>, a path from the repository's root.</summary>
    /// <param name="relative">For example <c>tools/part_views.json</c>.</param>
    /// <returns>The absolute path.</returns>
    public static string At(string relative) =>
        Path.GetFullPath(Path.Combine(ProjectSettings.GlobalizePath("res://"), RootFromProject, relative));
}
