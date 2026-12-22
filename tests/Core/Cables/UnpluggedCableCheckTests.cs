using System.Linq;
using PcShop.Core.Checks;
using PcShop.Core.Jobs;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Change 0038, R10 and AC10's machine-check half (Kieron, 22 Dec 2026: "m4 needs to report missing cable as an error"): at a hint level with cables an unplugged cable is an error; at the default level a fitted part counts as connected.</summary>
public class UnpluggedCableCheckTests
{
    private static ShopData Job(params string[] unplugged)
    {
        var text = ShopTests.ShippedText();
        if (unplugged.Length > 0)
        {
            text = text.Replace("\"mainsPluggedIn\": true,", $"\"mainsPluggedIn\": true, \"unplugged\": [{string.Join(", ", unplugged.Select(id => $"\"{id}\""))}],", System.StringComparison.Ordinal);
        }

        return ShopData.Parse(text, TestParts.Catalogue).Value;
    }

    [Theory]
    [InlineData("p8", "P8 board power lead")]
    [InlineData("p9", "P9 board power lead")]
    [InlineData("drive-power", "Drive power lead")]
    [InlineData("floppy-ribbon", "Floppy ribbon")]
    [InlineData("disk-ribbon", "Hard disk ribbon")]
    public void At_a_cable_level_an_unplugged_cable_is_an_error_naming_it(string id, string name)
    {
        var problem = Assert.Single(UnpluggedCables.Problems(Job(id), CableTestData.At(CableTestData.CableLevel)));

        Assert.Equal(new MachineProblem(id, UnpluggedCables.Kind, $"({name}) is unplugged", Severity.Error), problem);
        Assert.Equal(MachineReport.Invalid, MachineReport.Of("job", [problem]).ExitCode);
    }

    [Fact]
    public void Every_unplugged_cable_is_reported() =>
        Assert.Equal(["p9", "drive-power"], UnpluggedCables.Problems(Job("drive-power", "p9"), CableTestData.At(CableTestData.CableLevel)).Select(problem => problem.Part).OrderByDescending(id => id));

    [Fact]
    public void A_fully_wired_machine_is_clean() => Assert.Empty(UnpluggedCables.Problems(Job(), CableTestData.At(CableTestData.CableLevel)));

    [Fact]
    public void At_the_default_level_a_fitted_part_counts_as_connected_and_nothing_is_reported() =>
        Assert.Empty(UnpluggedCables.Problems(Job("p8"), CableTestData.At(PcShop.Core.Config.CableSettings.HighestLevel)));

    [Fact]
    public void A_job_that_unplugs_a_cable_the_machine_does_not_have_is_refused_naming_it() =>
        Assert.Contains("'sound'", Assert.Throws<System.InvalidOperationException>(() => UnpluggedCables.Problems(Job("sound"), CableTestData.At(CableTestData.CableLevel))).Message, System.StringComparison.Ordinal);
}
