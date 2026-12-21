using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Chassis;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Parts;

/// <summary>
/// Change 0036, M2 (AC4, AC5, AC8, AC10 for the drive cage, the hard disk and the floppy drive): the mouse takes each out of the machine (screws first), refuses with the reason shown,
/// shows each in the parts box as its own model (the cage with its disk), puts each back, and the turn given in the hand view is kept. What the rules say is tested in core
/// (<c>DriveTakeOutTests</c>); here is only what the engine adds: the screws drawn at the model's points, the nodes, the box and the mouse.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class DriveRefitTest
{
    private const string CageBay = "slot.bay_525_upper";
    private const string DiskSlot = "slot.drive_35";
    private const string FloppyBay = "slot.bay_35";
    private const int ScrewsEach = 2;
    private const int SupplyScrews = 4;
    private const int BoardScrews = 6;
    private const int ThreeParts = 3;
    private const int OnePart = 1;
    private const int FirstInBox = 0;
    private const float QuarterTurnPixels = 40;
    private const float Half = 0.5f;

    private static readonly Place Cage = new("drive-5.25", CageBay);
    private static readonly Place Disk = new("drive-3.5", DiskSlot, CageBay);
    private static readonly Place Floppy = new("drive-3.5", FloppyBay);

    private static Node3D NodeAt(Bench bench, Place place) => bench.Assembly.Drives.Single(drive => drive.Place == place).Node;

    private static Node3D BodyOf(Node3D model, string name) => Nodes.Find<Node3D>(model, name);

    [TestCase]
    public async Task Each_of_the_cage_the_disk_and_the_floppy_drive_has_its_screws_of_the_chassis_drawn_and_the_tray_counts_them()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        AssertThat(bench.FixingScrewCount).IsEqual((ThreeParts * ScrewsEach) + SupplyScrews + BoardScrews);
        foreach (var place in new[] { Cage, Disk, Floppy })
        {
            var views = bench.FixingScrewsAt(place);
            AssertThat(views.Count).IsEqual(ScrewsEach);
            for (var index = 0; index < views.Count; index++)
            {
                AssertThat(views[index].State).IsSame(chassis.ScrewsOf(place)[index]);
            }
        }

        AssertThat(HudOf(runner).Tray.Tray.Capacity).IsEqual(Screws(runner).Count + bench.BracketScrewCount + bench.FixingScrewCount);
        await StartAt.DriveScrewsOut(runner, Floppy);
        AssertThat(chassis.ScrewsOf(Floppy).All(screw => screw.IsOut)).IsTrue();
        AssertThat(chassis.ScrewsOf(Cage).Any(screw => screw.IsOut)).IsFalse();
    }

    [TestCase]
    public async Task Dragging_the_floppy_drive_up_with_its_screws_in_shows_why_and_leaves_it_where_it_is()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CoverOff(runner);
        var from = await ShowPart(runner, BodyOf(NodeAt(bench, Floppy), "floppy_drive")) ?? throw new System.InvalidOperationException("the floppy drive cannot be seen");
        await LiftCard(runner, from);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.ScrewIn.Reason());
        await Release(runner);
        AssertThat(bench.Shop.Machine.Chassis.PartAt(Floppy)).IsNotNull();
        AssertThat(NodeAt(bench, Floppy).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
    }

    [TestCase]
    public async Task The_floppy_drive_dragged_into_the_box_lies_there_and_dragged_back_is_fitted_and_held_by_its_screws_again()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.DriveScrewsOut(runner, Floppy);
        var unit = chassis.PartAt(Floppy)!.Unit;
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, BodyOf(NodeAt(bench, Floppy), "floppy_drive")) ?? throw new System.InvalidOperationException("the floppy drive cannot be seen");
        await DragCard(runner, from, BoxPoint(runner));
        AssertThat(chassis.PartAt(Floppy)).IsNull();
        AssertThat(NodeAt(bench, Floppy).Visible).IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(OnePart);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(OnePart);
        AssertThat(chassis.IsFitted(unit)).IsFalse();
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }

        await DragBoxPartTo(runner, FirstInBox, "floppy_drive", OnSlotPlaneOver(runner, FloppyBay));
        AssertThat(chassis.PartAt(Floppy)?.Unit).IsEqual(unit);
        AssertThat(NodeAt(bench, Floppy).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(chassis.PartsHeld).IsFalse();
        foreach (var screw in chassis.ScrewsOf(Floppy))
        {
            screw.Refit(ScrewState.MaxHoldSeconds);
        }

        AssertThat(chassis.PartsHeld).IsTrue();
    }

    [TestCase]
    public async Task The_hard_disk_dragged_out_of_its_cage_lies_in_the_box_with_the_cage_still_fitted_and_dragged_back_is_fitted_again()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.DriveScrewsOut(runner, Disk);
        var disk = chassis.PartAt(Disk)!;
        var cage = chassis.PartAt(Cage);
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, BodyOf(NodeAt(bench, Disk), "hard_disk")) ?? throw new System.InvalidOperationException("the hard disk cannot be seen");
        await DragCard(runner, from, BoxPoint(runner));
        AssertThat(chassis.PartAt(Disk)).IsNull();
        AssertThat(chassis.PartAt(Cage)).IsSame(cage);
        AssertThat(NodeAt(bench, Disk).Visible).OverrideFailureMessage("the disk is still drawn in the machine").IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(OnePart);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(OnePart);
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }

        await DragBoxPartTo(runner, FirstInBox, "hard_disk", OnSlotPlaneOver(runner, DiskSlot));
        AssertThat(chassis.PartAt(Disk)).IsSame(disk);
        AssertThat(NodeAt(bench, Disk).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(chassis.PartsHeld).IsFalse();
        foreach (var screw in chassis.ScrewsOf(Disk))
        {
            screw.Refit(ScrewState.MaxHoldSeconds);
        }

        AssertThat(chassis.PartsHeld).IsTrue();
    }

    [TestCase]
    public async Task The_cage_lies_in_the_box_with_its_disk_in_it_and_goes_back_with_the_disk_still_fitted()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.DriveScrewsOut(runner, Cage);
        var disk = chassis.PartAt(Disk)!;
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, BodyOf(NodeAt(bench, Cage), "drive_cage")) ?? throw new System.InvalidOperationException("the cage cannot be seen");
        await DragCard(runner, from, BoxPoint(runner));
        AssertThat(chassis.PartAt(Cage)).IsNull();
        AssertThat(chassis.PartAt(Disk)).IsNull();
        AssertThat(NodeAt(bench, Disk).Visible).OverrideFailureMessage("the disk is still drawn in the machine").IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(OnePart);
        var held = Nodes.Find<Node3D>(bench.BoxView.Cards[FirstInBox], BenchProps.HeldName);
        AssertThat(held.Visible).OverrideFailureMessage("the cage in the box shows no disk").IsTrue();
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }

        await DragBoxPartTo(runner, FirstInBox, "drive_cage", OnSlotPlaneOver(runner, CageBay));
        AssertThat(chassis.PartAt(Disk)).IsSame(disk);
        AssertThat(NodeAt(bench, Disk).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(chassis.PartsHeld).IsFalse();
        foreach (var screw in chassis.ScrewsOf(Cage))
        {
            screw.Refit(ScrewState.MaxHoldSeconds);
        }

        AssertThat(chassis.PartsHeld).IsTrue();
    }

    [TestCase]
    public async Task The_turn_given_to_a_part_in_the_hand_view_is_kept_for_it_when_it_is_put_down_and_when_it_goes_back()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.DriveScrewsOut(runner, Floppy);
        var unit = chassis.PartAt(Floppy)!.Unit;
        var drawn = NodeAt(bench, Floppy).Basis;
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, BodyOf(NodeAt(bench, Floppy), "floppy_drive")) ?? throw new System.InvalidOperationException("the floppy drive cannot be seen");
        await DragCard(runner, from, BoxPoint(runner));
        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("the floppy drive did not come up in the hand view").IsTrue();
        var middle = new Vector2(TestFrames.Width, TestFrames.Height) * Half;
        await Drag(runner, MouseButton.Left, middle, middle + new Vector2(QuarterTurnPixels, QuarterTurnPixels));
        var turned = HandViewOf(runner).Pivot.Basis;
        await PutDownHeldPart(runner);
        var kept = bench.Turns.Of(unit);
        AssertThat(kept).IsNotNull();
        AssertThat(kept!.Value.IsEqualApprox(turned)).IsTrue();
        await DragBoxPartTo(runner, FirstInBox, "floppy_drive", OnSlotPlaneOver(runner, FloppyBay));
        AssertThat(chassis.PartAt(Floppy)?.Unit).IsEqual(unit);
        AssertThat(bench.Turns.Of(unit)!.Value.IsEqualApprox(turned)).IsTrue();
        AssertThat(NodeAt(bench, Floppy).Basis.IsEqualApprox(turned * drawn)).OverrideFailureMessage("the floppy drive in its bay is not drawn with the turn kept for it").IsTrue();
    }
}
