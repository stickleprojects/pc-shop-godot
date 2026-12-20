using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PcShop.Core.Tests;
using Xunit;

namespace PcShop.Tools.Tests;

/// <summary>
/// AC9 (change 0028): the bench holds no rule of its own. The report's source and the command's (every <c>.cs</c> under <c>tools/PartBench/src</c>) compare no size, slot
/// or power figure: the marks come from the one call to <see cref="FittedPart.Problems"/>. The check is a plain reading of the source, shown to bite by a fixture that has such a
/// comparison; the review (docs/review-rules.md) is the second check.
/// </summary>
public class PartBenchHasNoRulesTests
{
    // A comparison written with spaces round it (generics and lambdas have none): <, >, <=, >=, == and !=.
    private static readonly Regex Comparison = new(@" (?:<=|>=|==|!=|<|>) ");

    // The figures a rule would compare: a model's size, a slot's opening, what a slot takes or a part fits, a part's power.
    private static readonly Regex Figure = new(@"\.Size\b|\bFound\b|\bAllowed\b|\bOpening\b|\bAmps\b|\bTakes\b|\bFits\b|\bDraws\b|\bSupplies\b|\bTouchAllowance\b");

    // PartReport, PartReportText, PartReportFit and the command.
    private const int MinimumSources = 4;

    private const string TheCall = ".Problems(";

    private static IEnumerable<string> Code(string source) =>
        source.Split('\n').Select(line => line.Trim()).Where(line => !line.StartsWith("//", StringComparison.Ordinal));

    private static List<string> Violations(string source) =>
        Code(source).Where(line => Comparison.IsMatch(line) && Figure.IsMatch(line) && !line.Contains(TheCall, StringComparison.Ordinal)).ToList();

    // Every source of the bench under the root, however deep.
    private static List<string> BenchSources(string root) =>
        SourceWalk.Files(root).Where(file => file.StartsWith("tools/PartBench/src/", StringComparison.Ordinal)).ToList();

    private static List<string> CommittedBenchSources()
    {
        var files = BenchSources(PartBenchRepo.Root());
        Assert.True(files.Count >= MinimumSources, "the bench's sources were not found");
        return files;
    }

    private static List<string> ViolationsUnder(string root, IEnumerable<string> files) =>
        files.SelectMany(file => Violations(File.ReadAllText(Path.Combine(root, file))).Select(line => $"{file}: {line}")).ToList();

    [Fact]
    public void The_bench_compares_no_size_slot_or_power_figure()
    {
        Assert.Empty(ViolationsUnder(PartBenchRepo.Root(), CommittedBenchSources()));
    }

    [Fact]
    public void A_new_file_that_compares_a_figure_is_found_with_no_list_edited()
    {
        using var tree = new TempSources().With("tools/PartBench/src/NewArea/New.cs", "if (slot.Takes == part.Fits) { }");
        Assert.Single(ViolationsUnder(tree.Root, BenchSources(tree.Root)));
    }

    [Fact]
    public void The_marks_come_from_one_call_to_the_machine_checks_problems()
    {
        var calls = CommittedBenchSources().SelectMany(file => Code(File.ReadAllText(Path.Combine(PartBenchRepo.Root(), file)))).Count(line => line.Contains(TheCall, StringComparison.Ordinal));
        Assert.Equal(1, calls);
    }

    [Theory]
    [InlineData("if (model.Size.X > opening.Width) { }")]
    [InlineData("var tooWide = found > allowed + 1; // Found")]
    [InlineData("if (slot.Takes == part.Fits) { }")]
    [InlineData("var over = part.Power.Draws[\"+5V\"].Amps >= 1.0;")]
    public void The_check_flags_a_source_that_compares_a_figure(string line)
    {
        Assert.NotEmpty(Violations($"class Fixture {{\n    {line}\n}}"));
    }

    [Fact]
    public void The_check_lets_the_one_call_and_plain_code_pass()
    {
        Assert.Empty(Violations("var own = node.Problems(inside).Where(problem => problem.Part == name);\nvar sizes = new List<SizeFigure>();\nx => x.Opening;\n// a Found > b"));
    }
}
