using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>
/// Change 0036, M4 (AC20): at hint level 10 the slots the part in hand can go in light up, the bin's list is sorted and greyed and hovering an empty slot filters it; at level 1 none of that is
/// given and a refused drop still says why. Which hint is given at which level, and what fits where, is core's (<c>HintsTests</c>); here is only what the engine adds: the lit edges, the rows drawn
/// greyed and in order, the filter from the pointer, and that the list is drawn again only when what it shows changes.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HintsTest
{
    private const string OtherConnector = "slot.isa.2";
    private const string FloppyBay = "slot.bay_35";
    private const int OneBox = 1;
    private const int TwoParts = 2;
    private const float PointSlack = 0.02f;
    private const float Middle = 0.5f;
    private const float NearTheBottom = 0.97f;

    private static readonly Place Graphics = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.CardConnector);
    private static readonly Place Controller = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.ControllerConnector);
    private static readonly Place Floppy = new("drive-3.5", FloppyBay);

    [TestCase]
    public async Task At_level_10_with_the_desk_empty_the_list_puts_the_case_first_and_greys_every_other_part()
    {
        using var _ = ShopDataPath.Use(ShopDataPath.ApartJob);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var list = HudOf(runner).BinList;
        var bench = BenchOf(runner);
        AssertThat(list.PartButtons.Count).IsEqual(bench.Shop.Box.Count);
        AssertThat(list.Rows[0].Row.Unit).IsEqual(bench.Shop.Machine.Chassis.Unit);
        var greyed = list.Greyed;
        AssertThat(greyed[0]).OverrideFailureMessage("the case, which fits the desk, is greyed").IsFalse();
        AssertThat(greyed.Skip(1).All(grey => grey)).OverrideFailureMessage("a part that fits nowhere yet is not greyed").IsTrue();
        AssertThat(list.PartButtons[1].Modulate).IsEqual(PcShop.Game.Jobs.BinListPanel.GreyedColour);
        AssertThat(list.PartButtons[0].Modulate).IsEqual(Colors.White);
    }

    [TestCase]
    public async Task At_level_10_the_slots_a_carried_card_can_go_in_light_up_and_go_dark_when_it_is_put_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, Graphics);
        var outlines = Nodes.Find<PcShop.Game.Display.Outlines>(runner, "Outlines");
        AssertThat(outlines.SlotBoxes.Count).OverrideFailureMessage("a slot is lit with nothing in hand").IsEqual(0);
        AssertThat(bench.Cards.Carry.TryLiftFromBox(bench.Shop.Box.At(0).Unit)).IsNull();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var fits = bench.SlotHints.Lit;
        AssertThat(fits.Count).OverrideFailureMessage("no slot is lit for the card in hand").IsGreater(0);
        AssertThat(fits.All(place => place.Takes == PcShop.Core.Parts.Motherboard.IsaTakes)).OverrideFailureMessage("a slot that does not take a card is lit").IsTrue();
        AssertThat(outlines.SlotBoxes.Count).IsEqual(fits.Count);
        var point = bench.Assembly.IsaPoints[OtherConnector].GlobalPosition;
        AssertThat(outlines.SlotBoxes.Any(box => box.Grow(PointSlack).HasPoint(point))).OverrideFailureMessage("the empty connector is not inside a lit box").IsTrue();
        bench.Cards.Carry.Drop(CarryTarget.Box, Graphics);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(outlines.SlotBoxes.Count).OverrideFailureMessage("a slot is still lit with nothing in hand").IsEqual(0);
    }

    [TestCase]
    public async Task At_level_10_the_pointer_over_an_empty_slot_filters_the_list_to_the_parts_that_fit_it_and_the_list_is_drawn_again_only_for_that()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, Graphics, Floppy);
        var list = HudOf(runner).BinList;
        AssertThat(list.PartButtons.Count).IsEqual(TwoParts);
        var before = list.Rebuilds;
        runner.SimulateMouseMove(SlotPoint(runner, OtherConnector));
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.SlotHints.Hovered).IsEqual(PcShop.Core.Chassis.Chassis.IsaPlace(OtherConnector));
        AssertThat(list.PartButtons.Count).OverrideFailureMessage("the list is not filtered to the card").IsEqual(OneBox);
        AssertThat(list.Texts[0]).Contains("graphics card");
        AssertThat(list.Rebuilds).IsEqual(before + 1);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(list.Rebuilds).OverrideFailureMessage("the list was drawn again with nothing changed").IsEqual(before + 1);
        runner.SimulateMouseMove(new Vector2(TestFrames.Width * Middle, TestFrames.Height * NearTheBottom));
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.SlotHints.Hovered).IsNull();
        AssertThat(list.PartButtons.Count).IsEqual(TwoParts);
    }

    [TestCase]
    public async Task At_level_1_no_slot_is_lit_the_list_is_in_the_bins_order_with_nothing_greyed_or_filtered_and_a_refusal_still_says_why()
    {
        using var level = CareerSettingsPath.Use(CareerSettingsPath.LevelOne);
        using var noCables = CableLevel.Off();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, Controller, Floppy);
        var list = HudOf(runner).BinList;
        AssertThat(list.Greyed.Any(grey => grey)).OverrideFailureMessage("a row is greyed at level 1").IsFalse();
        var shown = list.Rows.Select(row => row.Row.Unit).Take(TwoParts).ToList();
        for (var index = 0; index < TwoParts; index++)
        {
            AssertThat(shown[index] == bench.Shop.Box.At(index).Unit).OverrideFailureMessage("the list is not in the bin's order").IsTrue();
        }

        runner.SimulateMouseMove(SlotPoint(runner, OtherConnector));
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(bench.SlotHints.Hovered).IsNull();
        AssertThat(list.PartButtons.Count).IsEqual(TwoParts);
        // the view is put right before the target is worked out: the target depends on where the camera is
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(bench.BoxView.Cards[0], "drive_controller_card")) ?? throw new System.InvalidOperationException("the card in the box cannot be seen");
        await DragCard(runner, from, OnSlotPlaneOver(runner, FloppyBay));
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the card was not lifted and carried to the drive bay").IsNotNull();
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.WrongKind.Reason());
        AssertThat(Nodes.Find<PcShop.Game.Display.Outlines>(runner, "Outlines").SlotBoxes.Count).OverrideFailureMessage("a slot is lit at level 1").IsEqual(0);
    }
}
