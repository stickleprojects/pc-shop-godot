using System.Text.RegularExpressions;
using Xunit;

namespace PcShop.Tools.Tests;

/// <summary>AC8 (change 0028, R6): the report says nothing of the part, or the machine, being healthy or not healthy as a whole; the check that says so is shown to bite.</summary>
public class PartReportWordingTests
{
    // Whole-part verdict wording: "healthy" (so also "not healthy") and "all pass(es)" in any case, and a bare capital "OK" (the marks are PASS, FAIL and NOTE).
    private static readonly Regex Verdict = new(@"\b(?:healthy|all\s+pass(?:es)?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex BareOk = new(@"\bOK\b", RegexOptions.CultureInvariant);

    private static bool SaysVerdict(string text) => Verdict.IsMatch(text) || BareOk.IsMatch(text);

    [Theory]
    [InlineData(PartBenchRepo.HardDiskId)]
    [InlineData(PartBenchRepo.FaultyCardId)]
    public void The_report_gives_no_verdict_on_the_part_as_a_whole(string id)
    {
        Assert.False(SaysVerdict(PartBenchRepo.ReportText(id)));
    }

    [Theory]
    [InlineData("The part is healthy.")]
    [InlineData("This card is not healthy: the video stage failed.")]
    [InlineData("Everything is OK.")]
    [InlineData("All pass.")]
    [InlineData("All passes, so the machine is fine.")]
    public void The_check_finds_a_verdict_in_a_text_that_has_one(string text)
    {
        Assert.True(SaysVerdict(text));
    }

    [Fact]
    public void The_check_leaves_the_marks_alone()
    {
        Assert.False(SaysVerdict("- **PASS** Size against its slot\n- **FAIL** Room\n- **NOTE** Size; ok to look at"));
    }
}
