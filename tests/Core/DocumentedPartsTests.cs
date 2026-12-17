using System;
using System.IO;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// The README (the first job's account) and docs/model-data.md (the models list) must name the power supply,
/// its fan, the hard disk and the blank drive bay covers that the case shows (change 0017, AC31).
/// </summary>
public class DocumentedPartsTests
{
    private static string Read(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
        {
            dir = dir.Parent;
        }

        var root = dir?.FullName ?? throw new InvalidOperationException("project.godot not found above the test");
        return File.ReadAllText(Path.Combine(root, file));
    }

    [Theory]
    [InlineData("README.md", "Power supply")]
    [InlineData("README.md", "Power supply fan")]
    [InlineData("README.md", "Hard disk")]
    [InlineData("README.md", "blank drive bay covers")]
    [InlineData("docs/model-data.md", "Power supply")]
    [InlineData("docs/model-data.md", "Power supply fan")]
    [InlineData("docs/model-data.md", "Hard disk")]
    [InlineData("docs/model-data.md", "Blank 5.25-inch cover")]
    [InlineData("docs/model-data.md", "Blank 3.5-inch cover")]
    public void Document_names_the_part(string file, string part)
    {
        Assert.Contains(part, Read(file), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("docs/model-data.md", "`pieces`")]
    [InlineData("docs/model-data.md", "`removable`")]
    [InlineData("docs/parts.md", "## A piece held in its parent's folder")]
    [InlineData("docs/parts.md", "`removable` must be given and must be `false`")]
    [InlineData("docs/pc-architecture.md", "a part of the tree with no id of its own")]
    public void Document_describes_the_pieces_a_part_holds_in_its_parents_folder(string file, string text)
    {
        Assert.Contains(text, Read(file), StringComparison.Ordinal);
    }
}
