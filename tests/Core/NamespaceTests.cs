using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0031, AC28: every namespace in the sources is listed in docs/project-structure.md and matches its folder, and every
/// listed namespace has its folder.
/// </summary>
public partial class NamespaceTests
{
    private const string Document = "docs/project-structure.md";

    /// <summary>The folders the rule covers, and the namespace of each one's root.</summary>
    private static readonly (string Folder, string Namespace)[] Roots =
    [
        ("src/Domain", "PcShop.Domain"),
        ("src/Core", "PcShop.Core"),
        ("src/Controller", "PcShop.Controller"),
        ("src/Presentation", "PcShop.Presentation"),
        ("src/Game", "PcShop.Game"),
        ("tests/InEngine", "PcShop.Tests"),
    ];

    /// <summary>Folders that hold build output or generated files, not our sources; hidden folders are skipped too.</summary>
    private static readonly string[] Generated = ["bin", "obj", "gdunit4_testadapter_v5"];

    [Fact]
    public void The_sources_follow_the_document()
    {
        var root = ShopTests.RepoRoot();
        Assert.Empty(Problems(root, Listed(File.ReadAllText(Path.Combine(root, Document)))));
    }

    // AC29: the areas hold every type of these three, so the document must not allow their roots again.
    [Fact]
    public void The_document_lists_no_root_namespace_of_the_core_the_game_or_their_tests()
    {
        var listed = Listed(File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), Document)));
        Assert.Empty(listed.Keys.Intersect(["PcShop.Core", "PcShop.Game", "PcShop.Tests"]));
    }

    [Fact]
    public void The_project_instructions_link_the_document()
    {
        Assert.Contains(Document, File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "CLAUDE.md")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("src/Domain/Parts/A.cs", "PcShop.Domain.Gadgets", "not listed")]
    [InlineData("src/Core/Gadgets/A.cs", "PcShop.Core.Gadgets", "not listed")]
    [InlineData("src/Core/Parts/A.cs", "PcShop.Domain.Parts", "does not match its folder")]
    [InlineData("src/Core/A.cs", "PcShop.Core", "not listed")]
    [InlineData("src/Game/A.cs", "PcShop.Game", "not listed")]
    [InlineData("tests/InEngine/A.cs", "PcShop.Tests", "not listed")]
    [InlineData("src/Controller/A.cs", "PcShop.Presentation", "does not match its folder")]
    [InlineData("src/Presentation/A.cs", "PcShop.Core.Parts", "does not match its folder")]
    [InlineData("src/Game/Parts/A.cs", "PcShop.Core.Parts", "does not match its folder")]
    [InlineData("tests/InEngine/Parts/A.cs", "PcShop.Game.Parts", "does not match its folder")]
    public void A_source_against_the_document_is_named(string file, string space, string problem)
    {
        using var tree = new Tree();
        tree.Write(file, $"namespace {space};\n");
        var found = Assert.Single(Problems(tree.Root, tree.Listed));
        Assert.StartsWith(file + ": " + space, found, StringComparison.Ordinal);
        Assert.Contains(problem, found, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("src/Domain/Parts")]
    [InlineData("src/Core/Parts")]
    [InlineData("src/Controller")]
    [InlineData("src/Presentation")]
    [InlineData("src/Game/Parts")]
    [InlineData("tests/InEngine/Parts")]
    public void A_listed_namespace_with_no_folder_is_named(string folder)
    {
        using var tree = new Tree();
        Directory.Delete(Path.Combine(tree.Root, folder), recursive: true);
        var found = Assert.Single(Problems(tree.Root, tree.Listed));
        Assert.Contains("has no folder " + folder, found, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"^\| `(?<namespace>PcShop[\w.]*)` \| `(?<folder>[^`]+)` \|", RegexOptions.Multiline)]
    private static partial Regex Row();

    [GeneratedRegex(@"^\s*namespace\s+(?<namespace>[\w.]+)", RegexOptions.Multiline)]
    private static partial Regex Declaration();

    /// <summary>The namespaces the document's table lists, each with its folder.</summary>
    private static Dictionary<string, string> Listed(string document)
    {
        var listed = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match row in Row().Matches(document))
        {
            listed[row.Groups["namespace"].Value] = row.Groups["folder"].Value;
        }

        Assert.NotEmpty(listed);
        return listed;
    }

    private static List<string> Problems(string root, Dictionary<string, string> listed)
    {
        var problems = listed
            .Where(entry => !Directory.Exists(Path.Combine(root, entry.Value)))
            .Select(entry => $"{entry.Key} is listed but has no folder {entry.Value}")
            .ToList();
        foreach (var (folder, space) in Roots)
        {
            var top = Path.Combine(root, folder);
            if (!Directory.Exists(top))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(top, "*.cs", SearchOption.AllDirectories))
            {
                var parts = Path.GetRelativePath(top, file).Split(Path.DirectorySeparatorChar);
                var folders = parts[..^1];
                if (folders.Any(name => name.StartsWith('.') || Generated.Contains(name)))
                {
                    continue;
                }

                var expected = string.Join('.', folders.Prepend(space));
                var name = folder + "/" + string.Join('/', parts);
                foreach (Match declared in Declaration().Matches(File.ReadAllText(file)))
                {
                    var actual = declared.Groups["namespace"].Value;
                    if (!listed.ContainsKey(actual))
                    {
                        problems.Add($"{name}: {actual} is not listed in {Document}");
                    }
                    else if (actual != expected)
                    {
                        problems.Add($"{name}: {actual} does not match its folder, which is {expected}");
                    }
                }
            }
        }

        return problems;
    }

    /// <summary>A fixture repository: one listed namespace and its folder for each root.</summary>
    private sealed class Tree : IDisposable
    {
        public Tree()
        {
            foreach (var (folder, space) in Roots)
            {
                var area = folder is "src/Controller" or "src/Presentation" ? string.Empty : "Parts";
                var listedFolder = area.Length == 0 ? folder : folder + "/" + area;
                Directory.CreateDirectory(Path.Combine(Root, listedFolder));
                Listed[area.Length == 0 ? space : space + "." + area] = listedFolder;
            }
        }

        public string Root { get; } = Directory.CreateTempSubdirectory("namespaces").FullName;

        public Dictionary<string, string> Listed { get; } = new(StringComparer.Ordinal);

        public void Write(string file, string text)
        {
            var path = Path.Combine(Root, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text);
        }

        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
