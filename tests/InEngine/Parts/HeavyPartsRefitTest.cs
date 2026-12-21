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
/// Change 0036, M3 game half (AC4, AC5, AC7, AC10 for the power supply, the motherboard and the case): the mouse takes each out of the machine, is refused with the reason shown, shows each
/// in the parts box as its own model, and puts each back. What the rules say is tested in core (<c>RebuildTests</c>); here is only what the engine adds: the screws drawn at the models' points, the
/// nodes that hide and show, the carried and box models, and the mouse.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HeavyPartsRefitTest
{
    private const int SupplyScrews = 4;
    private const int BoardScrews = 6;
    private const int OnePart = 1;
    private const int FirstInBox = 0;
    private const string SupplyBody = "power_supply";
    private const string BoardBody = "motherboard";
    private const string CaseBodyName = "case_at_desktop";
    private const string SupplySlot = "slot.power_supply";
    private const string BoardSlot = "slot.motherboard";
    private const int PartsOfTheMachine = 7; // two cards, the cage with its disk, the floppy drive, the supply, the board and the case

    private static readonly Place Supply = PcShop.Core.Chassis.Chassis.SupplyPlace;
    private static readonly Place Board = PcShop.Core.Chassis.Chassis.BoardPlace;
    private static readonly Place Desk = PcShop.Core.Chassis.Chassis.DeskPlace;
    private static readonly Place Graphics = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.CardConnector);
    private static readonly Place Controller = PcShop.Core.Chassis.Chassis.IsaPlace(ChassisStates.ControllerConnector);
    private static readonly Place Cage = new("drive-5.25", "slot.bay_525_upper");
    private static readonly Place Floppy = new("drive-3.5", "slot.bay_35");

    // The parts that stand in the way of the board, then the board's own place: what is taken out so that the board comes next.
    private static readonly Place[] BeforeTheBoard = [Graphics, Controller, Cage, Floppy, Supply];

    private static Node3D NodeOf(Bench bench, Place place) =>
        place == Desk ? bench.Assembly.OnDesk.Node : bench.Assembly.FixedParts.Single(part => part.Place == place).Node;

    private static async Task HandViewClosed(ISceneRunner runner)
    {
        if (HandViewOf(runner).IsOpen)
        {
            await PutDownHeldPart(runner);
        }
    }

    // A frame position right over where the case stands on the bench, at the level of the card slots: where the carried case lands when it is let go "at home".
    private static Vector2 OverTheDesk(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var level = Nodes.Find<Node3D>(bench.CaseBody, ModelNames.ToGodotName(ChassisStates.CardConnector)).GlobalPosition.Y;
        var at = bench.Turntable.GlobalPosition;
        return CameraOf(runner).UnprojectPosition(new Vector3(at.X, level, at.Z));
    }

    [TestCase]
    public async Task The_supply_and_the_board_have_their_screws_of_the_chassis_drawn_at_the_models_points_and_the_tray_counts_them()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        foreach (var (place, count) in new[] { (Supply, SupplyScrews), (Board, BoardScrews) })
        {
            var views = bench.FixingScrewsAt(place);
            AssertThat(views.Count).IsEqual(count);
            for (var index = 0; index < views.Count; index++)
            {
                AssertThat(views[index].State).IsSame(chassis.ScrewsOf(place)[index]);
            }
        }

        AssertThat(HudOf(runner).Tray.Tray.Capacity).IsEqual(Screws(runner).Count + bench.BracketScrewCount + bench.FixingScrewCount);
        await StartAt.DriveScrewsOut(runner, Supply);
        AssertThat(chassis.ScrewsOf(Supply).All(screw => screw.IsOut)).IsTrue();
        AssertThat(chassis.ScrewsOf(Board).Any(screw => screw.IsOut)).IsFalse();
    }

    [TestCase]
    public async Task Dragging_the_supply_up_with_its_screws_in_shows_why_and_leaves_it_where_it_is()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CoverOff(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(NodeOf(bench, Supply), SupplyBody)) ?? throw new System.InvalidOperationException("the power supply cannot be seen");
        await LiftCard(runner, from);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.ScrewIn.Reason());
        await Release(runner);
        AssertThat(bench.Shop.Machine.Chassis.PowerSupply).IsNotNull();
        AssertThat(NodeOf(bench, Supply).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
    }

    [TestCase]
    public async Task The_supply_dragged_into_the_box_lies_there_and_dragged_back_is_fitted_and_held_by_its_screws_again()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.DriveScrewsOut(runner, Supply);
        var unit = chassis.PowerSupply!.Unit;
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(NodeOf(bench, Supply), SupplyBody)) ?? throw new System.InvalidOperationException("the power supply cannot be seen");
        await DragCard(runner, from, BoxPoint(runner));
        AssertThat(chassis.PowerSupply).IsNull();
        AssertThat(NodeOf(bench, Supply).Visible).OverrideFailureMessage("the supply is still drawn in the case").IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(OnePart);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(OnePart);
        AssertThat(Nodes.FindAll<Node3D>(bench.BoxView.Cards[FirstInBox], SupplyBody, atLeast: 1).Count).IsEqual(1);
        await HandViewClosed(runner);
        await DragBoxPartTo(runner, FirstInBox, SupplyBody, OnSlotPlaneOver(runner, SupplySlot));
        AssertThat(chassis.PowerSupply?.Unit).IsEqual(unit);
        AssertThat(NodeOf(bench, Supply).Visible).IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
        AssertThat(chassis.PartsHeld).IsFalse();
        foreach (var screw in chassis.ScrewsOf(Supply))
        {
            screw.Refit(ScrewState.MaxHoldSeconds);
        }

        AssertThat(chassis.ScrewsOf(Supply).All(screw => !screw.IsOut)).IsTrue();
    }

    [TestCase]
    public async Task With_the_power_on_the_supply_is_refused_and_the_reason_is_shown()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.DriveScrewsOut(runner, Supply);
        await StartAt.PoweredOn(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(NodeOf(bench, Supply), SupplyBody)) ?? throw new System.InvalidOperationException("the power supply cannot be seen");
        await LiftCard(runner, from);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.PowerMustBeOff.Reason());
        await Release(runner);
        AssertThat(bench.Shop.Machine.Chassis.PowerSupply).IsNotNull();
        AssertThat(bench.Shop.Box.Count).IsEqual(0);
    }

    [TestCase]
    public async Task Pulling_the_board_up_with_the_cards_and_drives_still_in_shows_that_they_are_in_the_way()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.DriveScrewsOut(runner, Board);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(NodeOf(bench, Board), BoardBody)) ?? throw new System.InvalidOperationException("the board cannot be seen");
        await LiftCard(runner, from, largePart: true);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.InTheWay.Reason());
        await Release(runner);
        AssertThat(bench.Shop.Machine.Chassis.Motherboard).IsNotNull();
        AssertThat(NodeOf(bench, Board).Visible).IsTrue();
    }

    [TestCase]
    public async Task The_board_dragged_into_the_box_lies_there_shrunk_to_fit_and_dragged_back_is_fitted_with_its_screws_out()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.PartsInBox(runner, BeforeTheBoard);
        await StartAt.DriveScrewsOut(runner, Board);
        var unit = chassis.Motherboard!.Unit;
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, Nodes.Find<Node3D>(NodeOf(bench, Board), BoardBody)) ?? throw new System.InvalidOperationException("the board cannot be seen");
        await DragCard(runner, from, BoxPoint(runner), largePart: true);
        AssertThat(chassis.Motherboard).IsNull();
        AssertThat(NodeOf(bench, Board).Visible).IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(BeforeTheBoard.Length + OnePart);
        var plate = Nodes.Find<MeshInstance3D>(bench.BoxView.Cards[^1], BoardBody);
        var lying = bench.PartsBox.GlobalTransform.AffineInverse() * plate.GlobalTransform * plate.GetAabb();
        var inside = bench.BoxView.Inside;
        AssertThat(lying.Size.X <= inside.Size.X && lying.Size.Z <= inside.Size.Z).OverrideFailureMessage("the board lies wider than the box").IsTrue();
        await HandViewClosed(runner);
        await DragBoxPartTo(runner, bench.BoxView.Cards.Count - 1, BoardBody, OnSlotPlaneOver(runner, BoardSlot), largePart: true);
        AssertThat(chassis.Motherboard?.Unit).IsEqual(unit);
        AssertThat(NodeOf(bench, Board).Visible).IsTrue();
    }

    [TestCase]
    public async Task Pulling_the_case_up_with_the_machine_still_in_it_shows_that_parts_are_in_the_way()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.CoverOff(runner);
        var from = await ShowPart(runner, bench.CaseBody) ?? throw new System.InvalidOperationException("the case cannot be seen");
        await LiftCard(runner, from, largePart: true);
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.InTheWay.Reason());
        await Release(runner);
        AssertThat(bench.Shop.Machine.Chassis.IsOnDesk).IsTrue();
        AssertThat(bench.Assembly.OnDesk.Node.Visible).IsTrue();
    }

    [TestCase]
    public async Task The_empty_case_dragged_off_the_desk_lies_in_the_box_and_dragged_back_stands_on_the_desk_again()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        await StartAt.PartsInBox(runner, [.. BeforeTheBoard, Board]);
        var unit = chassis.Unit;
        await ShowWholeBench(runner);
        var from = await ShowPart(runner, bench.CaseBody) ?? throw new System.InvalidOperationException("the empty case cannot be seen");
        await DragCard(runner, from, BoxPoint(runner), largePart: true);
        AssertThat(chassis.IsOnDesk).IsFalse();
        AssertThat(bench.Assembly.OnDesk.Node.Visible).OverrideFailureMessage("the case is still drawn on the desk").IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(PartsOfTheMachine);
        await HandViewClosed(runner);
        await DragBoxPartTo(runner, bench.BoxView.Cards.Count - 1, CaseBodyName, OverTheDesk(runner), largePart: true);
        AssertThat(chassis.IsOnDesk).IsTrue();
        AssertThat(chassis.Unit).IsEqual(unit);
        AssertThat(bench.Assembly.OnDesk.Node.Visible).IsTrue();
    }

    [TestCase]
    public async Task Every_part_of_the_machine_taken_out_lies_in_the_box_at_once_each_as_its_own_model()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await StartAt.PartsInBox(runner, [.. BeforeTheBoard, Board, Desk]);
        AssertThat(bench.Shop.Box.Count).IsEqual(PartsOfTheMachine);
        AssertThat(bench.BoxView.Cards.Count(model => model.Visible)).IsEqual(PartsOfTheMachine);
        foreach (var body in new[] { SupplyBody, BoardBody, CaseBodyName, "drive_cage", "floppy_drive", "vga_card" })
        {
            AssertThat(bench.BoxView.Cards.Count(model => Nodes.FindAll<Node3D>(model, body, atLeast: 0).Count > 0)).OverrideFailureMessage($"the box shows no model with a '{body}'").IsEqual(1);
        }
    }
}
