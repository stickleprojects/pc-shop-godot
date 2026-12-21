using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// Change 0036, M3 (AC18, AC22): a part is taken from the bin's list into the hand view, turned, carried and dropped by the mouse: fitted on a slot of its kind, refused with its reason on a slot of another
/// kind and on one that is taken; and a job that starts taken apart is rebuilt from the bin, part by part, into a machine that starts up. The rules (which slot takes what, what blocks it) are core's
/// (<c>TakeOutTests</c>, <c>RebuildTests</c>); here is only what the engine adds: the list, the hand view, the drawn models in any connector and the mouse.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class RebuildFromBinTest
{
    private const string OtherConnector = "slot.isa.2";
    private const string FloppyBay = "slot.bay_35";
    private const string DiskSlot = "slot.drive_35";
    private const float QuarterTurnPixels = 40;
    private const float Half = 0.5f;
    private const int OnePart = 1;
    private const string GraphicsBody = "vga_card";

    private static readonly Place Graphics = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.CardConnector);
    private static readonly Place Controller = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.ControllerConnector);

    // The parts of the machine and where each goes: its model, a node of its model to take hold of, and the slot's point in the case. In the order a machine is built.
    private static readonly (string Model, string Body, string Slot, bool Large)[] BuildOrder =
    [
        ("base/case/at-desktop", "case_at_desktop", string.Empty, true),
        ("base/motherboard/mb386", "motherboard", "slot.motherboard", true),
        ("base/power-supply/abc1", "power_supply", "slot.power_supply", false),
        ("base/drive-cage/cage525", "drive_cage", "slot.bay_525_upper", false),
        ("base/hard-disk/hd40", "hard_disk", DiskSlot, false),
        ("base/floppy-drive/fd35", "floppy_drive", FloppyBay, false),
        ("base/graphics-card/vga16", GraphicsBody, ChassisStates.CardConnector, false),
        ("base/drive-controller/dc16", "drive_controller_card", ChassisStates.ControllerConnector, false),
    ];

    private static async Task HandViewClosed(ISceneRunner runner)
    {
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }
    }

    // The part in the bin that is of <model>, taken from the list into the hand view, turned a little and put down: it lies in the bin again, with the turn kept.
    private static async Task<Basis> PickAndTurn(ISceneRunner runner, string model)
    {
        var bench = BenchOf(runner);
        var index = Enumerable.Range(0, bench.Shop.Box.Count).First(i => bench.Shop.Box.At(i).ModelId == model);
        // the list is sorted by what fits (the career's hints), so the part's row is found by its id, not by its place in the bin
        await Click(runner, HudOf(runner).BinList.ButtonOf(bench.Shop.Box.At(index).Unit) ?? throw new System.InvalidOperationException($"the {model} has no row in the list"));
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage($"the {model} in the list did not come up in the hand view").IsTrue();
        var middle = new Vector2(TestFrames.Width, TestFrames.Height) * Half;
        await Drag(runner, MouseButton.Left, middle, middle + new Vector2(QuarterTurnPixels, QuarterTurnPixels));
        var turned = HandViewOf(runner).Pivot.Basis;
        await PutDownHeldPart(runner);
        AssertThat(bench.Turns.Of(bench.Shop.Box.At(index).Unit)!.Value.IsEqualApprox(turned)).IsTrue();
        return turned;
    }

    // With the whole bench in view, drags the part of <model> from the bin to the slot's point in the case and lets go there.
    private static async Task DragToSlot(ISceneRunner runner, string model, string body, string slot, bool large)
    {
        var bench = BenchOf(runner);
        var index = Enumerable.Range(0, bench.Shop.Box.Count).First(i => bench.Shop.Box.At(i).ModelId == model);
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(bench.BoxView.Cards[index], body)) ?? throw new System.InvalidOperationException($"the {model} in the bin cannot be seen");
        await DragCard(runner, from, slot.Length == 0 ? OverTheDesk(runner) : OnSlotPlaneOver(runner, slot), large);
    }

    [TestCase]
    public async Task A_card_from_the_list_turned_and_dropped_on_another_connector_is_fitted_and_drawn_there()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.PartsInBox(runner, Graphics);
        var unit = bench.Shop.Box.At(0).Unit;
        var turned = await PickAndTurn(runner, "base/graphics-card/vga16");
        await DragToSlot(runner, "base/graphics-card/vga16", GraphicsBody, OtherConnector, false);
        AssertThat(chassis.Motherboard!.CardIn(OtherConnector)?.Unit).IsEqual(unit);
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(HudOf(runner).BinList.PartButtons.Count).OverrideFailureMessage("the list still shows a part").IsEqual(0);
        var drawn = Nodes.Find<Node3D>(bench.Assembly.IsaPoints[OtherConnector], GraphicsBody);
        AssertThat(drawn.IsVisibleInTree()).OverrideFailureMessage("the card is not drawn in the connector it was dropped in").IsTrue();
        AssertThat(bench.SlotCardAt(ChassisStates.CardConnector).Visible).OverrideFailureMessage("the card is still drawn in the connector it came from").IsFalse();
        AssertThat(bench.Turns.Of(unit)!.Value.IsEqualApprox(turned)).IsTrue();
        // the card in a connector the job had none in comes with the chassis's bracket screw for it, drawn as a hole until it is screwed in
        AssertThat(bench.BracketScrewAt(OtherConnector).State).IsSame(chassis.BracketScrew(OtherConnector));
        AssertThat(bench.BracketScrewAt(OtherConnector).State.IsOut).IsTrue();
    }

    [TestCase]
    public async Task A_card_from_the_list_dropped_on_a_slot_of_another_kind_is_refused_with_the_reason_and_stays_in_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, Controller);
        await PickAndTurn(runner, "base/drive-controller/dc16");
        await DragToSlot(runner, "base/drive-controller/dc16", "drive_controller_card", FloppyBay, false);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.WrongKind.Reason());
        AssertThat(bench.Shop.Machine.CardIn(ChassisStates.ControllerConnector)).IsNull();
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the refused card is not in the hand").IsNotNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        await ClickAt(runner, OnSlotPlaneOver(runner, ChassisStates.ControllerConnector));
        AssertThat(bench.Shop.Machine.CardIn(ChassisStates.ControllerConnector)).OverrideFailureMessage("the card in the hand was not fitted by the next click").IsNotNull();
    }

    [TestCase]
    public async Task A_card_from_the_list_dropped_on_the_memory_is_refused_with_the_reason_and_stays_in_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, Controller);
        await PickAndTurn(runner, "base/drive-controller/dc16");
        await DragToSlot(runner, "base/drive-controller/dc16", "drive_controller_card", "slot.memory.1", false);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.WrongKind.Reason());
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the refused card is not in the hand").IsNotNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
    }

    [TestCase]
    public async Task A_card_from_the_list_dropped_on_a_connector_that_is_taken_is_refused_with_the_reason_and_stays_in_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, Controller);
        var taker = bench.Shop.Machine.CardIn(ChassisStates.CardConnector);
        await DragToSlot(runner, "base/drive-controller/dc16", "drive_controller_card", ChassisStates.CardConnector, false);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.SlotTaken.Reason());
        AssertThat(bench.Shop.Machine.CardIn(ChassisStates.CardConnector)).IsSame(taker);
        AssertThat(bench.Cards.Carry.Carried).OverrideFailureMessage("the refused card is not in the hand").IsNotNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
    }

    [TestCase]
    public async Task A_job_that_starts_taken_apart_is_rebuilt_from_the_list_by_hand_into_a_machine_that_starts_up()
    {
        using var _ = ShopDataPath.Use(ShopDataPath.ApartJob);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        AssertThat(chassis.IsOnDesk).IsFalse();
        AssertThat(bench.Assembly.OnDesk.Node.Visible).OverrideFailureMessage("the case is drawn on the empty desk").IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(BuildOrder.Length);
        AssertThat(HudOf(runner).BinList.PartButtons.Count).IsEqual(BuildOrder.Length);
        foreach (var (model, body, slot, large) in BuildOrder)
        {
            var before = bench.Shop.Box.Count;
            await DragToSlot(runner, model, body, slot, large);
            await HandViewClosed(runner);
            AssertThat(bench.Shop.Box.Count).OverrideFailureMessage($"the {model} was not fitted: {HudOf(runner).Message.Text.Text}").IsEqual(before - 1);
        }

        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(chassis.IsOnDesk).IsTrue();
        AssertThat(bench.Assembly.OnDesk.Node.Visible).IsTrue();
        AssertThat(chassis.Motherboard).IsNotNull();
        AssertThat(chassis.PowerSupply).IsNotNull();
        AssertThat(bench.Shop.Machine.CardIn(ChassisStates.CardConnector)).IsNotNull();
        AssertThat(bench.Shop.Machine.CardIn(ChassisStates.ControllerConnector)).IsNotNull();
        AssertThat(chassis.PartAt(new Place("drive-3.5", FloppyBay))).IsNotNull();
        AssertThat(chassis.PartAt(new Place("drive-3.5", DiskSlot, "slot.bay_525_upper"))).IsNotNull();
        await StartAt.PoweredOn(runner);
        AssertThat(bench.Shop.Machine.IsPoweredOn).IsTrue();
        AssertThat(bench.Shop.Machine.BootedSinceChange).OverrideFailureMessage("the rebuilt machine did not start up").IsTrue();
    }
}
