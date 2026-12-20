using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0031, AC9 to AC11: the game's folder holds one Godot project with no test code or test packages, and the in-engine test
/// project repeats the game's settings that Godot reads at engine start.
/// </summary>
public class GameProjectTests
{
    private const string GameFolder = "src/Game";
    private const string TestsFolder = "tests/InEngine";
    private const string ProjectFile = "PcShop.csproj";
    private const string SettingsFile = "project.godot";

    /// <summary>The names of the packages that run tests, or a part of them.</summary>
    private static readonly string[] TestPackages = ["gdUnit4", "Microsoft.NET.Test", "xunit", "coverlet"];

    [Fact]
    public void The_game_project_has_no_test_packages_and_compiles_no_test_sources()
    {
        var project = XDocument.Parse(Read(GameFolder, ProjectFile));
        var packages = project.Descendants("PackageReference").Select(reference => (string?)reference.Attribute("Include") ?? string.Empty);
        Assert.DoesNotContain(packages, package => TestPackages.Any(test => package.Contains(test, StringComparison.OrdinalIgnoreCase)));
        Assert.DoesNotContain(project.Descendants("Compile"), item => item.Attribute("Include") is not null);
        Assert.Empty(project.Descendants("WithTests"));
    }

    [Fact]
    public void The_games_folder_holds_one_project_beside_its_settings()
    {
        var folder = Path.Combine(ShopTests.RepoRoot(), GameFolder);
        Assert.Equal(ProjectFile, Path.GetFileName(Assert.Single(Directory.GetFiles(folder, "*.csproj", SearchOption.AllDirectories))));
        Assert.Equal(Path.Combine(folder, SettingsFile), Assert.Single(Directory.GetFiles(folder, SettingsFile, SearchOption.AllDirectories)));
    }

    [Theory]
    [InlineData("display")]
    [InlineData("rendering")]
    [InlineData("pc_shop")]
    public void The_test_project_repeats_the_games_settings(string section)
    {
        var game = Section(Read(GameFolder, SettingsFile), section);
        Assert.NotEmpty(game);
        Assert.Equal(game, Section(Read(TestsFolder, SettingsFile), section));
    }

    private static string Read(string folder, string file) => File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), folder, file));

    private static string[] Section(string settings, string name) =>
        settings.Split('\n')
            .Select(line => line.Trim())
            .SkipWhile(line => line != $"[{name}]")
            .Skip(1)
            .TakeWhile(line => !line.StartsWith('['))
            .Where(line => line.Length > 0)
            .ToArray();
}
