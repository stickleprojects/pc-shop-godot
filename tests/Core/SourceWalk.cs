using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PcShop.Core.Tests;

/// <summary>
/// The sources the checks that read source text search (change 0034): every <c>.cs</c> under <c>src/</c> and each <c>tools/*/src</c> of a tree, found by walking the folders,
/// so a new file is searched with no list to edit.
/// </summary>
internal static class SourceWalk
{
    /// <summary>The sources under <paramref name="root"/>, as paths relative to it with <c>/</c> between the names, in order; build output (<c>bin</c>, <c>obj</c>) is left out.</summary>
    public static IReadOnlyList<string> Files(string root)
    {
        var tools = Path.Combine(root, "tools");
        var folders = (Directory.Exists(tools) ? Directory.GetDirectories(tools).Select(tool => Path.Combine(tool, "src")) : [])
            .Prepend(Path.Combine(root, "src"));
        return folders.Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
            .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
            .Where(file => !file.Split('/').Any(name => name is "bin" or "obj"))
            .Order(StringComparer.Ordinal)
            .ToList();
    }
}

/// <summary>A tree of made-up sources in the temporary folder, to show that a check finds a new file in a new place.</summary>
internal sealed class TempSources : IDisposable
{
    /// <summary>The tree's root.</summary>
    public string Root { get; } = Directory.CreateTempSubdirectory("pcshop-sources-").FullName;

    /// <summary>Writes <paramref name="text"/> to the file at <paramref name="path"/> under the root.</summary>
    public TempSources With(string path, string text)
    {
        var file = Path.Combine(Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
        return this;
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
