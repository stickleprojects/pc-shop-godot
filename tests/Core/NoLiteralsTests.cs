using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// The game reads its limits and positions from the models (docs/model-data.md), so none of them may
/// be written into the game's own code. The numbers to look for are read from the model files.
/// </summary>
public class NoLiteralsTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "project.godot")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("project.godot not found above the test");
    }

    // The JSON chunk of a .glb: a 12-byte header, then 4-byte length, 4-byte type, the JSON.
    private static JsonDocument GlbJson(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var length = (int)BitConverter.ToUInt32(bytes, 12);
        return JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, length));
    }

    private static List<double> ViewNumbers()
    {
        using var json = GlbJson(Path.Combine(RepoRoot(), "assets/models/case_at_desktop.glb"));
        foreach (var node in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            if (node.TryGetProperty("extras", out var extras) && extras.TryGetProperty(ModelData.ViewClosedKey, out var view))
            {
                return view.EnumerateArray().Select(n => n.GetDouble()).ToList();
            }
        }

        throw new InvalidOperationException("the case model has no view.closed extra");
    }

    // The five screw points' translations in the case model (case-local, glTF axes): every number of each.
    private static List<double> ScrewPointNumbers()
    {
        using var json = GlbJson(Path.Combine(RepoRoot(), "assets/models/case_at_desktop.glb"));
        var numbers = new List<double>();
        foreach (var node in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            var name = node.GetProperty("name").GetString() ?? "";
            if (name.StartsWith("screw.M3.", StringComparison.Ordinal))
            {
                numbers.AddRange(node.GetProperty("translation").EnumerateArray().Select(n => Math.Round(n.GetDouble(), 5)));
            }
        }

        return numbers;
    }

    private static string WithoutCommentsAndStrings(string source)
    {
        source = Regex.Replace(source, @"/\*.*?\*/", " ", RegexOptions.Singleline);
        source = Regex.Replace(source, @"//[^\n]*", " ");
        return Regex.Replace(source, "\"(\\\\.|[^\"\\\\])*\"", "\"\"");
    }

    private static IEnumerable<string> GameCode() =>
        Directory.EnumerateFiles(Path.Combine(RepoRoot(), "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

    // Every way of writing a number as a literal: 60, 60.0, 60f, 1.6, 1.60, .62, 0.62.
    private static Regex LiteralOf(double value)
    {
        var text = Regex.Escape(value.ToString("0.#####", CultureInfo.InvariantCulture));
        var withoutLeadingZero = text.StartsWith("0\\.", StringComparison.Ordinal) ? text[1..] : text;
        var trailingZeros = text.Contains("\\.", StringComparison.Ordinal) ? "0*" : @"(\.0+)?";
        return new Regex($@"(?<![\w.]){text}{trailingZeros}[fFdDmM]?(?![\w.])|(?<![\w.]){withoutLeadingZero}{trailingZeros}[fFdDmM]?(?![\w.])");
    }

    [Fact]
    public void The_case_model_has_view_limits_to_look_for()
    {
        Assert.Equal(5, ViewNumbers().Count);
    }

    [Fact]
    public void No_code_writes_the_models_view_limits_as_a_literal()
    {
        // 0 is a legitimate number everywhere, so it cannot be searched for.
        var numbers = ViewNumbers().Where(n => n != 0).Distinct().ToList();
        Assert.NotEmpty(numbers);
        var found = new List<string>();
        foreach (var file in GameCode())
        {
            var code = WithoutCommentsAndStrings(File.ReadAllText(file));
            foreach (var number in numbers.Where(n => LiteralOf(n).IsMatch(code)))
            {
                found.Add($"{Path.GetFileName(file)} writes {number.ToString(CultureInfo.InvariantCulture)}");
            }
        }

        Assert.Empty(found);
    }

    [Fact]
    public void The_case_model_has_five_screw_points_to_look_for()
    {
        var numbers = ScrewPointNumbers();
        Assert.Equal(15, numbers.Count);
        Assert.True(numbers.Distinct().Count(n => n != 0) >= 4, "the points differ in more than one number");
    }

    [Fact]
    public void No_code_writes_a_screw_coordinate_as_a_literal()
    {
        // The model's own numbers (5 points, 3 coordinates), 0 left out as in the view limits test.
        var numbers = ScrewPointNumbers().Where(n => n != 0).Select(Math.Abs).Distinct().ToList();
        Assert.NotEmpty(numbers);
        var found = new List<string>();
        foreach (var file in GameCode())
        {
            var code = WithoutCommentsAndStrings(File.ReadAllText(file));
            foreach (var number in numbers.Where(n => LiteralOf(n).IsMatch(code)))
            {
                found.Add($"{Path.GetFileName(file)} writes {number.ToString(CultureInfo.InvariantCulture)}");
            }
        }

        Assert.Empty(found);
    }

    [Fact]
    public void The_search_does_find_a_literal_that_is_there()
    {
        var code = WithoutCommentsAndStrings("var a = 60; var b = 1.60f; var c = .62; // 22 here\nvar s = \"22\";");
        Assert.Matches(LiteralOf(60), code);
        Assert.Matches(LiteralOf(1.6), code);
        Assert.Matches(LiteralOf(0.62), code);
        Assert.DoesNotMatch(LiteralOf(22), code);
        Assert.DoesNotMatch(LiteralOf(6), code);
        Assert.DoesNotMatch(LiteralOf(160), code);
    }

    [Fact]
    public void The_search_does_find_a_literal_on_a_line_after_a_path_string()
    {
        var code = WithoutCommentsAndStrings("var p = \"res://a/b.wav\";\nconst double A = 60;\nvar c = '\"'; var d = 22; var v = @\"x\"\"//y\"; var e = 0.62;");
        Assert.Matches(LiteralOf(60), code);
        Assert.Matches(LiteralOf(22), code);
        Assert.Matches(LiteralOf(0.62), code);
    }
}
