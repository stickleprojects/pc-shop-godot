using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using PcShop.Controller;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Jobs;

/// <summary>
/// Change 0036, M3 (AC17): the parts bin's list panel shows one row for each part in the bin and one counted row for the loose screws, draws them again only when the bin changes, and a click
/// on a part's row takes that part into the hand view. Which rows there are is core's (<c>BinList</c>, tested in <c>RebuildTests</c>); here is only what the engine adds: the panel, its buttons and the click.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class BinListTest
{
    private const int TwoParts = 2;
    private const int TwoPartsAndTheScrews = 3;

    private static readonly PcShop.Core.Chassis.Place Graphics = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.CardConnector);
    private static readonly PcShop.Core.Chassis.Place Controller = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.ControllerConnector);

    [TestCase]
    public async Task The_panel_is_hidden_while_the_bin_is_empty_and_shows_each_part_and_the_loose_screws_once_they_are_in()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var list = HudOf(runner).BinList;
        AssertThat(list.Visible).IsFalse();
        AssertThat(list.Texts.Count).IsEqual(0);
        await StartAt.PartsInBox(runner, Graphics, Controller);
        var loose = BenchOf(runner).Shop.Machine.Chassis.Screws.Count(screw => screw.IsOut);
        AssertThat(list.Visible).IsTrue();
        AssertThat(list.Texts.Count).IsEqual(TwoPartsAndTheScrews);
        AssertThat(list.PartButtons.Count).IsEqual(TwoParts);
        AssertThat(list.Texts[0]).Contains("card");
        AssertThat(list.Texts[0]).Contains("was in");
        AssertThat(list.Texts[^1]).IsEqual($"{loose} loose screws");
    }

    [TestCase]
    public async Task The_rows_are_drawn_again_when_the_bin_changes_and_not_otherwise()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var list = HudOf(runner).BinList;
        await StartAt.CardScrewOut(runner, ChassisStates.CardConnector);
        var before = list.Rebuilds;
        list.Refresh();
        list.Refresh();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(list.Rebuilds).IsEqual(before);
        await StartAt.SlotCardToBox(runner);
        AssertThat(list.Rebuilds).IsEqual(before + 1);
    }

    [TestCase]
    public async Task A_click_on_a_part_s_row_takes_that_part_into_the_hand_view()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, Graphics);
        var list = HudOf(runner).BinList;
        AssertThat(HandViewOf(runner).IsOpen).IsFalse();
        await Click(runner, list.PartButtons[0]);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("the part in the list did not come up in the hand view").IsTrue();
        AssertThat(HandViewOf(runner).HeldFrom).IsEqual(PartPlace.Box);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
    }
}
