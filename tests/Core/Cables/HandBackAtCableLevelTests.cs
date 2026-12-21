using System.Linq;
using PcShop.Core.Jobs;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Change 0038, M3 (Kieron's playthrough, 21 Dec 2026): a machine with cables is handed back and ticked as one without them is; the cables change only what a loose plug disconnects.</summary>
public class HandBackAtCableLevelTests
{
    // The first job's machine starts up in this many seconds (machine.startUpSeconds).
    private const double StartUp = 1;

    private static HandBackResult HandBack(Shop shop) => shop.Job.TryHandBack(HandBackFacts.From(shop.Machine, shop.Data.Parts.CardConnector!), shop.Wallet);

    [Theory]
    [InlineData(CableTestData.CableLevel)]
    [InlineData(10)]
    public void A_machine_as_it_comes_in_ticks_card_secure_cover_on_and_its_screws(int level)
    {
        var shop = CableTestData.Open(level);
        shop.Job.Accept();

        HandBack(shop);

        var marks = shop.Job.Criteria.Select(criterion => criterion.Check).Zip(shop.Job.Marks).ToDictionary(pair => pair.First, pair => pair.Second);
        Assert.Equal(CriterionMark.Met, marks[CriterionCheck.CardSecure]);
        Assert.Equal(CriterionMark.Met, marks[CriterionCheck.CoverOn]);
        Assert.Equal(CriterionMark.Met, marks[CriterionCheck.CoverScrewsIn]);
    }

    [Theory]
    [InlineData(CableTestData.CableLevel)]
    [InlineData(10)]
    public void A_working_machine_with_every_cable_plugged_in_booted_and_handed_back_ticks_every_item_and_pays(int level)
    {
        var shop = CableTestData.Open(level);
        shop.Job.Accept();
        shop.Machine.PowerOn();
        shop.Machine.Advance(StartUp);
        shop.Machine.PowerOff();

        var result = HandBack(shop);

        Assert.Equal(HandBackOutcome.Paid, result.Outcome);
        Assert.All(shop.Job.Marks, mark => Assert.Equal(CriterionMark.Met, mark));
    }
}
