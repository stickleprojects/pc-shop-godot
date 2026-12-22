using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Jobs;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Playtest.PlayerHands;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;
using CoreChassis = PcShop.Core.Chassis.Chassis;

namespace PcShop.Tests.Playtest;

/// <summary>
/// The feature playtest of change 0036, how a part is handled rather than which part: the board and the case lift only on a long pull, a part let go on the empty bench goes to the parts bin, one let go
/// on the bin is gone, the slots light while a part is carried at hint level 10, and at level 1 nothing lights and a refusal still says why. All through the camera and the mouse, the part's screw
/// undone with the screwdriver; outside <c>make test</c> (category Playtest).
/// </summary>
[TestSuite]
[RequireGodotRuntime]
[TestCategory("Playtest")]
public class HandlingPlaytest
{
    private static readonly PartKind Graphics = PartKind.All.First(kind => kind.Place == PartKind.GraphicsPlace);
    private static readonly PartKind Controller = PartKind.All.First(kind => kind.Place == PartKind.ControllerPlace);
    private static readonly PartKind Board = PartKind.All.First(kind => kind.Place == CoreChassis.BoardPlace);
    private static readonly PartKind Case = PartKind.All.First(kind => kind.Place == CoreChassis.DeskPlace);

    [TestCase]
    public async Task The_board_and_the_case_lift_only_on_a_long_pull_and_a_short_one_leaves_them_where_they_are()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await OpenTheCase(runner);
        foreach (var place in PartKind.BeforeTheBoard)
        {
            await TakeOutByHand(runner, place, PartKind.All.First(kind => kind.Place == place).Body, large: false);
        }

        await UndoScrews(runner, ScrewsAt(bench, Board.Place));
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(NodeAt(bench, Board.Place), Board.Body)) ?? throw new System.InvalidOperationException("the board cannot be seen");
        await LiftCard(runner, from, largePart: false);
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the board lifted on a short pull").IsNull();
        await Release(runner);
        AssertThat(bench.Shop.Machine.Chassis.Motherboard).IsNotNull();
        await ShowWholeBench(runner);
        await TakeOutByHand(runner, Board.Place, Board.Body, large: true);
        AssertThat(bench.Shop.Machine.Chassis.Motherboard).OverrideFailureMessage("the board did not lift on a long pull").IsNull();

        await ShowWholeBench(runner);
        from = await ShowPart(runner, bench.CaseBody) ?? throw new System.InvalidOperationException("the case cannot be seen");
        await LiftCard(runner, from, largePart: false);
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the case lifted on a short pull").IsNull();
        await Release(runner);
        AssertThat(bench.Shop.Machine.Chassis.IsOnDesk).IsTrue();
        await TakeOutByHand(runner, Case.Place, Case.Body, large: true);
        AssertThat(bench.Shop.Machine.Chassis.IsOnDesk).OverrideFailureMessage("the case did not lift on a long pull").IsFalse();
    }

    [TestCase]
    public async Task A_part_let_go_on_the_empty_bench_goes_to_the_parts_bin_and_one_let_go_on_the_bin_is_gone()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await OpenTheCase(runner);
        var unit = UnitAt(bench, Graphics.Place);
        await UndoScrews(runner, ScrewsAt(bench, Graphics.Place));
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(NodeAt(bench, Graphics.Place), Graphics.Body)) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await DragCard(runner, from, BenchPoints.EmptyBench);
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("a card let go on the empty bench is still in the hand").IsNull();
        AssertThat(bench.Shop.Box.Find(unit)).OverrideFailureMessage("a card let go on the empty bench is not in the parts bin").IsNotNull();
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }

        // out of the bin, over the empty bench again: it stays in the bin
        await LiftFromBin(runner, unit, Graphics.Body, large: false);
        await MoveTo(runner, BenchPoints.EmptyBench);
        await Release(runner);
        AssertThat(bench.Cards.Carry.Carried).IsNull();
        AssertThat(bench.Shop.Box.Find(unit)).OverrideFailureMessage("a part from the bin let go on the empty bench left the bin").IsNotNull();

        // and over the bin panel: gone
        await LiftFromBin(runner, unit, Graphics.Body, large: false);
        await MoveTo(runner, BinPoint(runner));
        await Release(runner);
        AssertThat(bench.Cards.Carry.Carried).IsNull();
        AssertThat(bench.Shop.Box.Find(unit)).OverrideFailureMessage("a part let go on the bin is still in the parts bin").IsNull();
        AssertThat(HudOf(runner).BinList.ButtonOf(unit)).OverrideFailureMessage("the list still shows the binned part").IsNull();
    }

    [TestCase]
    public async Task At_hint_level_10_the_slots_that_take_the_carried_card_light_and_go_dark_when_it_is_let_go()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var outlines = Nodes.Find<Outlines>(runner, "Outlines");
        await OpenTheCase(runner);
        var unit = await TakeOutByHand(runner, Graphics.Place, Graphics.Body, large: false);
        AssertThat(outlines.SlotBoxes.Count).OverrideFailureMessage("a slot is lit with nothing in hand").IsEqual(0);
        await LiftFromBin(runner, unit, Graphics.Body, large: false);
        AssertThat(bench.SlotHints.Lit.Count).OverrideFailureMessage("no slot is lit for the card in hand").IsGreater(0);
        AssertThat(bench.SlotHints.Lit.All(place => place.Takes == Motherboard.IsaTakes)).OverrideFailureMessage("a slot that does not take a card is lit").IsTrue();
        AssertThat(outlines.SlotBoxes.Count).IsEqual(bench.SlotHints.Lit.Count);
        await MoveTo(runner, BenchPoints.EmptyBench);
        await Release(runner);
        AssertThat(outlines.SlotBoxes.Count).OverrideFailureMessage("a slot is still lit once the card is let go").IsEqual(0);
    }

    [TestCase]
    public async Task At_hint_level_1_no_slot_lights_and_the_list_is_in_the_bins_order_but_a_refused_drop_still_says_why()
    {
        using var level = CareerSettingsPath.Use(CareerSettingsPath.LevelOne);
        using var noCables = CableLevel.Off();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var outlines = Nodes.Find<Outlines>(runner, "Outlines");
        await OpenTheCase(runner);
        var controller = await TakeOutByHand(runner, Controller.Place, Controller.Body, large: false);
        var graphics = await TakeOutByHand(runner, Graphics.Place, Graphics.Body, large: false);
        var list = HudOf(runner).BinList;
        AssertThat(list.Greyed.Any(grey => grey)).OverrideFailureMessage("a row is greyed at level 1").IsFalse();
        AssertThat(list.Rows[0].Row.Unit).OverrideFailureMessage("the list is not in the bin's order").IsEqual(controller);
        AssertThat(list.Rows[1].Row.Unit).IsEqual(graphics);
        await LiftFromBin(runner, controller, Controller.Body, large: false);
        AssertThat(bench.SlotHints.Lit.Count).OverrideFailureMessage("a slot is lit at level 1").IsEqual(0);
        AssertThat(outlines.SlotBoxes.Count).IsEqual(0);
        await MoveTo(runner, OnSlotPlaneOver(runner, Controller.Wrong.First(slot => slot.StartsWith("slot.bay", System.StringComparison.Ordinal))));
        await Release(runner);
        AssertThat(ShowsARefusal(runner)).OverrideFailureMessage($"no refusal at level 1: '{HudOf(runner).Message.Text.Text}'").IsTrue();
        AssertThat(bench.Cards.Carry.Carried?.Unit).IsEqual(controller);
        await ClickAt(runner, OnSlotPlaneOver(runner, Controller.RightSlot));
        AssertThat(bench.Shop.Machine.Chassis.PartAt(Controller.Place)?.Unit).IsEqual(controller);
    }
}
