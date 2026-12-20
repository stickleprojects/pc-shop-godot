using System;

namespace PcShop.Analyzers;

/// <summary>Tells which repository folder a source file is in, from its path, whatever the path separator.</summary>
internal static class SourcePaths
{
    /// <summary>The path with every backslash turned into a forward slash.</summary>
    public static string Normalize(string path) => path.Replace('\\', '/');

    /// <summary>True when the file is in the folder, for example <c>src/Core/</c>, at any depth below it.</summary>
    public static bool IsUnder(string path, string folder)
    {
        var normalized = Normalize(path);
        var wanted = folder.EndsWith("/", StringComparison.Ordinal) ? folder : folder + "/";
        return normalized.StartsWith(wanted, StringComparison.Ordinal)
            || normalized.IndexOf("/" + wanted, StringComparison.Ordinal) >= 0;
    }

    /// <summary>True when the file's path ends with the given path, for example <c>tests/InEngine/Support/Wait.cs</c>.</summary>
    public static bool IsFile(string path, string file)
    {
        var normalized = Normalize(path);
        return normalized == file || normalized.EndsWith("/" + file, StringComparison.Ordinal);
    }
}
