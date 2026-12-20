using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using PcShop.Controller;
using PcShop.Core.Parts;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// The game reads its limits and positions from the models (docs/model-data.md), so none of them may
/// be written into the game's own code. The numbers to look for are read from the model files.
/// </summary>
public class NoLiteralsTests
{
    // In a .glb, a header comes first; the JSON chunk follows it, led by its length and its type, and then the JSON itself.
    private const int HeaderBytes = 12;
    private const int ChunkLengthBytes = 4;
    private const int ChunkTypeBytes = 4;
    private const int JsonLengthOffset = HeaderBytes;
    private const int JsonOffset = HeaderBytes + ChunkLengthBytes + ChunkTypeBytes;

    // The case model: five view numbers, five screw points of three coordinates each. Screw coordinates are compared
    // to the decimal places the model stores them to, and the points must differ in at least some of their numbers.
    private const int ViewNumberCount = 5;
    private const int ScrewPoints = 5;
    private const int CoordinatesPerPoint = 3;
    private const int CoordinatePlaces = 5;
    private const int FewestDistinctNumbers = 4;

    // A move of the decimal point by one place: a number with a digit dropped is part of another, one with two added contains it.
    private const double DigitShift = 10;

    // The literals the search test writes into its sample code (the case model's view limits), and two it must not
    // find there: one that is only part of a limit's digits, and one whose digits only contain a limit's.
    private const double ElevationMax = TestValues.CaseElevationMax;
    private const double ZoomOut = TestValues.CaseZoomOut;
    private const double ZoomIn = TestValues.CaseZoomIn;
    private const double StartElevation = TestValues.CaseStartElevation;
    private const double PartOfAnother = ElevationMax / DigitShift;
    private const double ContainsAnother = ZoomOut * DigitShift * DigitShift;

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "PcShop.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("PcShop.sln not found above the test");
    }

    // The JSON chunk of a .glb.
    private static JsonDocument GlbJson(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var length = (int)BitConverter.ToUInt32(bytes, JsonLengthOffset);
        return JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, JsonOffset, length));
    }

    private static List<double> ViewNumbers()
    {
        using var json = GlbJson(Path.Combine(RepoRoot(), "src/Game/assets/parts/base/case/at-desktop/model.glb"));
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
        using var json = GlbJson(Path.Combine(RepoRoot(), "src/Game/assets/parts/base/case/at-desktop/model.glb"));
        var numbers = new List<double>();
        foreach (var node in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            var name = node.GetProperty("name").GetString() ?? "";
            if (name.StartsWith("screw.M3.", StringComparison.Ordinal))
            {
                numbers.AddRange(node.GetProperty("translation").EnumerateArray().Select(n => Math.Round(n.GetDouble(), CoordinatePlaces)));
            }
        }

        return numbers;
    }

    // One pass, so a "//" inside a string is not a comment and a quote inside a comment is not a string:
    // block comments, line comments, verbatim strings, strings and char literals, whichever starts first.
    private static readonly Regex Skipped = new(
        @"/\*.*?\*/|//[^\n]*|@""(?:""""|[^""])*""|""(?:\\.|[^""\\\n])*""|'(?:\\.|[^'\\\n])+'",
        RegexOptions.Singleline);

    private static string WithoutCommentsAndStrings(string source) =>
        Skipped.Replace(source, m => m.Value.StartsWith('/') ? " " : "\"\"");

    // Constants whose value is the same as a model number by coincidence. Matched on the declaration (file and
    // constant name), never on the bare number: the same number written anywhere else still fails.
    private static readonly (string File, string Constant)[] Coincidences =
    {
        // The height the cover lifts to, 0.12 m, is not the screw coordinate 0.12 in the case model.
        ("CoverSequence.cs", "LiftMetres"),

        // A floor on the rails' pixel scale, 60 px per metre, is not the model's 60 degree view limit.
        ("RailProjection.cs", "MinPixelsPerMetre"),
    };

    private static string WithoutCoincidences(string file, string code)
    {
        foreach (var (name, constant) in Coincidences.Where(c => c.File == Path.GetFileName(file)))
        {
            code = Regex.Replace(code, $@"\b{Regex.Escape(constant)}\s*=\s*[^;]+;", " ");
        }

        return code;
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
        Assert.Equal(ViewNumberCount, ViewNumbers().Count);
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
            var code = WithoutCoincidences(file, WithoutCommentsAndStrings(File.ReadAllText(file)));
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
        Assert.Equal(ScrewPoints * CoordinatesPerPoint, numbers.Count);
        Assert.True(numbers.Distinct().Count(n => n != 0) >= FewestDistinctNumbers, "the points differ in more than one number");
    }

    [Fact]
    public void No_code_writes_a_screw_coordinate_as_a_literal()
    {
        // The model's own numbers (each screw point's coordinates), 0 left out as in the view limits test.
        var numbers = ScrewPointNumbers().Where(n => n != 0).Select(Math.Abs).Distinct().ToList();
        Assert.NotEmpty(numbers);
        var found = new List<string>();
        foreach (var file in GameCode())
        {
            var code = WithoutCoincidences(file, WithoutCommentsAndStrings(File.ReadAllText(file)));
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
        // The sample writes each limit the ways game code might: plainly, with a trailing zero and a float suffix,
        // and without its leading zero; the start elevation only in a comment and a string, where it does not count.
        var plain = ElevationMax.ToString(CultureInfo.InvariantCulture);
        var trailingZero = ZoomOut.ToString("0.0#####", CultureInfo.InvariantCulture) + "0f";
        var noLeadingZero = ZoomIn.ToString("#.#####", CultureInfo.InvariantCulture);
        var hidden = StartElevation.ToString(CultureInfo.InvariantCulture);
        var code = WithoutCommentsAndStrings(
            $"var a = {plain}; var b = {trailingZero}; var c = {noLeadingZero}; // {hidden} here\nvar s = \"{hidden}\";");
        Assert.Matches(LiteralOf(ElevationMax), code);
        Assert.Matches(LiteralOf(ZoomOut), code);
        Assert.Matches(LiteralOf(ZoomIn), code);
        Assert.DoesNotMatch(LiteralOf(StartElevation), code);
        Assert.DoesNotMatch(LiteralOf(PartOfAnother), code);
        Assert.DoesNotMatch(LiteralOf(ContainsAnother), code);
    }

    [Fact]
    public void The_search_does_find_a_literal_on_a_line_after_a_path_string()
    {
        // Each limit follows something that once hid the code after it: a "//" inside a string, a quote as a char,
        // and a verbatim string with a doubled quote and a "//".
        var elevation = ElevationMax.ToString(CultureInfo.InvariantCulture);
        var start = StartElevation.ToString(CultureInfo.InvariantCulture);
        var zoomIn = ZoomIn.ToString(CultureInfo.InvariantCulture);
        var code = WithoutCommentsAndStrings(
            $"var p = \"res://a/b.wav\";\nconst double A = {elevation};\nvar c = '\"'; var d = {start}; var v = @\"x\"\"//y\"; var e = {zoomIn};");
        Assert.Matches(LiteralOf(ElevationMax), code);
        Assert.Matches(LiteralOf(StartElevation), code);
        Assert.Matches(LiteralOf(ZoomIn), code);
    }
}
