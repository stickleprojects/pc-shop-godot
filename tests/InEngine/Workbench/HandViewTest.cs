using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Controller;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Parts;
using PcShop.Game.Workbench;
using PcShop.Tests.Support;
using PcShop.Domain.Chassis;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Workbench;

/// <summary>
/// 0018 M3, picking up and putting down (AC2, AC3, AC10, AC11, AC12, AC14, AC16), and M4, turning and nearness (AC5, AC7, AC10): a click with the hand on a loose card holds it up in the hand view, a click on the
/// background or Esc puts it back unchanged, the bench waits while it is held and the machine runs on, a card pulled from its slot into the parts box is
/// held at once, and a card still in its slot says it has to come out first; a left-drag and Q/E turn the held card so that each of its sides faces the camera, and the wheel, + and - and a right-drag bring it nearer and further. The card's model carries its own <c>hand.view</c> and close names (M5). Each case of the pick-up rules is in the Core tests (PickUpTests, PartCarryTests); each test here is one path from the mouse or keys to the screen.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class HandViewTest
{
    // The name of the card model's body node, which carries its label (and, here, its hand.view).
    private const string BodyName = "vga_card";

    // The card comes up with its chip side to the player: a quarter turn about the upright axis, as the hand view's own default does.
    private const double QuarterTurnDegrees = 90;

    // Chosen, not derived: how far, in pixels, the held part's middle may be from the frame's middle: the box of a part is not centred on its own geometry.
    private const float CentreTolerance = 12;

    // Chosen, not derived: how far the pointer is dragged on the background, in pixels, well past the wobble that still counts as a click.
    private const float BackgroundDrag = 60;

    // A box has eight corners, which Aabb.GetEndpoint numbers from 0.
    private const int BoxCorners = 8;

    // The card model's parts that carry a close name, and the names.
    private const string GpuChipName = "gpu_chip";
    private const string GpuChipLabel = "Graphics chip";
    private const string ContactsName = "edge_fingers";
    private const string ContactsLabel = "Gold contacts";
    private const string BenchCardLabel = "VGA card";
    private const string MemoryChipPattern = "memory_chip_*";
    private const string MemoryChipLabel = "Memory chip";
    private const string ScorchName = "scorch";
    private const string SootName = "scorch_soot";
    private const int MemoryChips = 6;

    // The words no written label may use (R10): the burnt patch is for the player to find by looking.
    private static readonly string[] ForbiddenWords = ["burnt", "dead"];

    // A mesh's face list gives each triangle's corners one after the other.
    private const int TriangleCorners = 3;

    // The size of the plain part that is not a card, in metres.
    private static readonly Vector3 PlainPartSize = new(0.12f, 0.05f, 0.08f);

    private const string PlainPartLabel = "Test part";

    // The card model's own axes (assets/parts/base/graphics-card/vga16/model.glb): the chips are on its +X face, the gold contacts run along its lower edge (-Y) and the bracket is at its -Z end; the back is -X.
    private static readonly Vector3 ChipSide = Vector3.Right;
    private static readonly Vector3 ContactEdge = Vector3.Down;
    private static readonly Vector3 BracketEnd = Vector3.Forward;
    private static readonly Vector3 BackSide = Vector3.Left;

    // Chosen, not derived: how far a drag goes to turn the part a quarter turn (90 degrees at HandHold's degrees a pixel), and a half turn.
    private static readonly float QuarterTurnDrag = (float)(QuarterTurnDegrees / HandHold.DegreesPerPixel);
    private static readonly float HalfTurnDrag = 2 * QuarterTurnDrag;

    // Chosen, not derived: how far a right-drag goes to bring the part clearly nearer or further, in pixels.
    private const float ZoomDrag = 40;

    // Chosen, not derived: how many frames Q or E is held down, long enough to roll the part visibly at HandHold's steady speed.
    private const int RollFrames = 40;

    // Chosen, not derived: the least the part's upright axis may swing sideways, as a share of its length, for a roll to count as seen.
    private const float RolledShare = 0.1f;

    // Puts hand.view and a label on a plain test part's extras, as a model carries them: it is then viewable. (The card's model carries its own.)
    private static void MakeViewable(Node3D part)
    {
        var extras = part.HasMeta(ModelExtras.MetaKey) ? part.GetMeta(ModelExtras.MetaKey).AsGodotDictionary().Duplicate() : new Godot.Collections.Dictionary();
        extras[ModelData.HandViewKey] = new Godot.Collections.Array { 0.0, -QuarterTurnDegrees, 0.0 };
        part.SetMeta(ModelExtras.MetaKey, extras);
    }

    // The frame position of the first face of a mesh that turns towards the camera (a part with several faces shows one of them), so a pointer put there is on the mesh.
    private static Vector2 FacingPoint(Camera3D camera, MeshInstance3D mesh) =>
        FacingPointOrNull(camera, mesh) ?? throw new System.InvalidOperationException($"no face of {mesh.Name} turns towards the camera");

    // A point on a face of the mesh, as seen from the camera: a face with the winding the boxes have first, else one wound the other way (a flat layer's one face is).
    private static Vector2? FacingPointOrNull(Camera3D camera, MeshInstance3D mesh)
    {
        var faces = mesh.Mesh.GetFaces();
        Vector2? other = null;
        for (var i = 0; i + TriangleCorners <= faces.Length; i += TriangleCorners)
        {
            var (a, b, c) = (mesh.GlobalTransform * faces[i], mesh.GlobalTransform * faces[i + 1], mesh.GlobalTransform * faces[i + TriangleCorners - 1]);
            var centre = (a + b + c) / TriangleCorners;
            var seen = (b - a).Cross(c - a).Dot(camera.GlobalPosition - centre);
            if (seen > 0)
            {
                return camera.UnprojectPosition(centre);
            }

            if (seen < 0)
            {
                other ??= camera.UnprojectPosition(centre);
            }
        }

        return other;
    }

    // The bought card on the rest place, viewable, and a frame position where the whole bench in view shows it.
    private static async Task<Vector2> BoughtCardPoint(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await ShowWholeBench(runner);
        return await ShowCard(runner, bench.RestCard) ?? throw new System.InvalidOperationException("the resting card cannot be seen");
    }

    // A click: the pointer arrives, the button goes down and comes up.
    private static async Task ClickAt(ISceneRunner runner, Vector2 at)
    {
        await PressAt(runner, at);
        await Release(runner);
    }

    // The bought card held up with the hand view directly (opening it with the mouse is the click tests' own path); where it is not what a test is about.
    private static async Task<Node3D> HoldBoughtCard(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var body = Nodes.Find<Node3D>(bench.RestCard, BodyName);
        HandViewOf(runner).TakeUp(body, PartPlace.Bench);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        return body;
    }

    // The rectangle a box covers when seen by a camera, not cut to the frame: so that a size is read even where the part is partly out of view.
    private static Rect2 ProjectedRect(Camera3D camera, Aabb box)
    {
        var points = Enumerable.Range(0, BoxCorners).Select(corner => camera.UnprojectPosition(box.GetEndpoint(corner))).ToList();
        var low = new Vector2(points.Min(p => p.X), points.Min(p => p.Y));
        var high = new Vector2(points.Max(p => p.X), points.Max(p => p.Y));
        return new Rect2(low, high - low);
    }

    private static float Area(Rect2 rect) => rect.Size.X * rect.Size.Y;

    private static bool IsOutOfView(Node3D part) =>
        Nodes.FindAll<VisualInstance3D>(part, "*").All(visual => visual.Layers == 0) && (part is not VisualInstance3D own || own.Layers == 0);

    private static async Task PressEscape(ISceneRunner runner)
    {
        runner.SimulateKeyPress(Key.Escape);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    [TestCase]
    public async Task A_click_with_the_hand_on_the_card_on_the_bench_holds_it_in_the_middle_larger_than_on_the_bench_with_the_bench_blurred()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        // the card's size on the bench as the player first sees it: the start view (the plan's table says the nearest zoom, which the whole part cannot beat and still fit the picture: see build.md, Deviations)
        var atStartView = Area(ProjectedRect(CameraOf(runner), MeshBox(bench.RestCard)));
        await ShowWholeBench(runner);
        var at = await ShowCard(runner, bench.RestCard) ?? throw new System.InvalidOperationException("the resting card cannot be seen");

        await ClickAt(runner, at);

        AssertThat(hand.IsOpen).OverrideFailureMessage("the click did not pick the card up").IsTrue();
        AssertThat(hand.HeldFrom).IsEqual(PartPlace.Bench);
        AssertHeldCloseUp(runner, hand, Nodes.Find<Node3D>(bench.RestCard, BodyName), atStartView);
    }

    // What a held card shows, wherever it came from (AC3): blurred bench, the card in the middle and larger than it was in the bench's start view, its original out of the picture, the panels hidden.
    private static void AssertHeldCloseUp(ISceneRunner runner, HandView hand, Node3D original, float atStartView)
    {
        AssertThat(hand.Blurred).IsTrue();
        var held = ProjectedRect(hand.Camera, MeshBox(hand.Held!));
        var middle = held.GetCenter().DistanceTo(new Rect2(Vector2.Zero, TestFrames.Size).GetCenter());
        AssertThat(middle).OverrideFailureMessage($"the held card is {middle} pixels off the middle of the picture").IsLess(CentreTolerance);
        AssertThat(Area(held)).OverrideFailureMessage($"the held card ({Area(held)} px, {held}) is not larger than the card in the bench's start view ({atStartView} px)").IsGreater(atStartView);
        AssertThat(IsOutOfView(original)).OverrideFailureMessage("the card on the bench is still in the picture").IsTrue();
        AssertThat(HudOf(runner).PanelsShown).IsFalse();
        AssertNotTinted(hand);
    }

    // The card under the pointer is tinted yellow on the bench when it is picked up; the held copy must not keep that.
    private static void AssertNotTinted(HandView hand) =>
        AssertThat(PartPicker.MeshesOf(hand.Held!).Any(mesh => mesh.MaterialOverlay is not null)).OverrideFailureMessage("the held card kept the bench's yellow tint").IsFalse();

    [TestCase]
    public async Task A_click_with_the_hand_on_a_card_in_the_parts_box_holds_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        bench.Shop.Box.Put(Card.DeadVga);
        var boxCard = Nodes.Find<Node3D>(bench.BoxView.Cards[0], BodyName);
        var atStartView = Area(ProjectedRect(CameraOf(runner), MeshBox(boxCard)));
        var at = await BoxCardPoint(runner, 0);

        await ClickAt(runner, at);

        AssertThat(hand.IsOpen).OverrideFailureMessage("the click did not pick the card up").IsTrue();
        AssertThat(hand.HeldFrom).IsEqual(PartPlace.Box);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertHeldCloseUp(runner, hand, boxCard, atStartView);
    }

    [TestCase]
    public async Task A_click_on_the_blurred_background_puts_the_card_back_where_it_was_unchanged()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        var body = await HoldBoughtCard(runner);
        var before = bench.RestCard.GlobalTransform;
        AssertThat(hand.IsOpen).IsTrue();

        await ClickAt(runner, BenchPoints.EmptyBench);

        AssertThat(hand.IsOpen).OverrideFailureMessage("a click on the background did not put the card down").IsFalse();
        AssertThat(hand.Blurred).IsFalse();
        AssertThat(IsOutOfView(body)).OverrideFailureMessage("the card is not back in the picture").IsFalse();
        AssertThat(bench.RestCard.Visible).IsTrue();
        AssertThat(bench.RestCard.GlobalTransform).IsEqual(before);
        AssertThat(HudOf(runner).PanelsShown).IsTrue();
        AssertThat(bench.Shop.RestPlace.Card).IsNotNull();
    }

    [TestCase]
    public async Task Esc_puts_the_card_back_without_opening_the_menu_and_the_next_Esc_opens_it()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        var menu = Nodes.Find<PauseMenu>(runner, "PauseMenu");
        var body = await HoldBoughtCard(runner);
        var before = bench.RestCard.GlobalTransform;

        await PressEscape(runner);

        AssertThat(hand.IsOpen).OverrideFailureMessage("Esc did not put the card down").IsFalse();
        AssertThat(menu.IsOpen).OverrideFailureMessage("the Esc that put the card down opened the menu").IsFalse();
        AssertThat(IsOutOfView(body)).IsFalse();
        AssertThat(bench.RestCard.Visible).IsTrue();
        AssertThat(bench.RestCard.GlobalTransform).IsEqual(before);
        try
        {
            await PressEscape(runner);
            AssertThat(menu.IsOpen).OverrideFailureMessage("the next Esc did not open the menu").IsTrue();
        }
        finally
        {
            runner.Scene().GetTree().Paused = false;
        }
    }

    [TestCase]
    public async Task A_drag_that_starts_on_the_background_does_not_put_the_card_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        await HoldBoughtCard(runner);

        await Drag(runner, MouseButton.Left, BenchPoints.EmptyBench, BenchPoints.EmptyBench + (Vector2.Right * BackgroundDrag));

        AssertThat(hand.IsOpen).OverrideFailureMessage("a drag on the background put the card down").IsTrue();
    }

    [TestCase]
    public async Task While_a_card_is_held_a_left_drag_does_not_turn_the_case()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await HoldBoughtCard(runner);
        var camera = CameraOf(runner);
        var before = camera.GlobalTransform;

        await Drag(runner, MouseButton.Left, BenchPoints.EmptyBench, BenchPoints.EmptyBench + (Vector2.Right * BackgroundDrag));
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(camera.GlobalPosition.DistanceTo(before.Origin)).OverrideFailureMessage("the view turned while the card was held").IsLess(Tolerances.Unmoved);
    }

    [TestCase]
    public async Task While_a_card_is_held_a_click_where_the_power_switch_is_does_not_switch_on_and_does_once_it_is_put_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        var rocker = Nodes.Find<Node3D>(bench.CaseBody, PowerSwitch.PartName);
        await Click(runner, HudOf(runner).Stock.Take);
        var at = await ShowPart(runner, rocker) ?? throw new System.InvalidOperationException("no view of the case shows the power switch");
        HandViewOf(runner).TakeUp(Nodes.Find<Node3D>(bench.RestCard, BodyName), PartPlace.Bench);
        await runner.SimulateFrames(TestFrames.SettleFrames);

        await ClickAt(runner, at);
        AssertThat(machine.IsPoweredOn).OverrideFailureMessage("the click reached the power switch behind the held card").IsFalse();

        // the same click, with nothing held (the first was the background's, which put the card down), is the switch's
        AssertThat(HandViewOf(runner).IsOpen).IsFalse();
        await ClickAt(runner, at);
        AssertThat(machine.IsPoweredOn).OverrideFailureMessage("the point was not the power switch").IsTrue();
    }

    [TestCase]
    public async Task While_a_card_is_held_the_machine_runs_on_its_fan_plays_its_checks_run_and_its_beep_sounds()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        await FitWorkingCard(runner);
        await ClickPowerSwitch(runner);
        AssertThat(machine.IsStartingUp).IsTrue();
        var logged = bench.Sound.Log.Entries.Count;
        var body = await HoldBoughtCard(runner);

        await WaitForChecks(runner);

        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("the card was put down while the machine started up").IsTrue();
        AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage("the fan stopped").IsTrue();
        AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage("no beep sounded during the start-up").IsGreater(logged);
        AssertThat(IsOutOfView(body)).OverrideFailureMessage("the original card came back into the picture").IsTrue();
    }

    [TestCase]
    public async Task A_card_pulled_from_the_slot_and_let_go_over_the_box_is_held_at_once_and_stays_in_the_box_when_put_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        await StartAt.BracketScrewOut(runner);

        await DragSlotCardToBox(runner);

        AssertThat(hand.IsOpen).OverrideFailureMessage("the card pulled into the box was not picked up").IsTrue();
        AssertNotTinted(hand);
        AssertThat(hand.HeldFrom).IsEqual(PartPlace.Box);
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        await PressEscape(runner);
        AssertThat(hand.IsOpen).IsFalse();
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
        AssertThat(bench.BoxView.Cards.Count).IsEqual(1);
    }

    // AC22: no lift. The held card and the eye are read on every frame from the first one that has the card up, and are where they stay.
    [TestCase("a click on the card on the bench")]
    [TestCase("a click on a card in the parts box")]
    [TestCase("a pull out of the slot")]
    public async Task The_card_is_at_its_full_held_size_and_place_from_the_first_frame_with_no_lift(string how)
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        var poses = new System.Collections.Generic.List<(Transform3D Card, Transform3D Eye)>();
        var framesInTheBoxUnheld = 0;
        var pulled = false;
        Vector2? clicked = null;
        switch (how)
        {
            case "a click on the card on the bench":
                clicked = await BoughtCardPoint(runner);
                break;
            case "a click on a card in the parts box":
                bench.Shop.Box.Put(Card.DeadVga);
                clicked = await BoxCardPoint(runner, 0);
                break;
            default:
                await StartAt.BracketScrewOut(runner);
                pulled = true;
                break;
        }

        var tree = runner.Scene().GetTree();
        tree.ProcessFrame += Read;
        try
        {
            if (clicked is { } at)
            {
                await PressAt(runner, at);
                AssertThat(hand.IsOpen).IsFalse();
                runner.SimulateMouseButtonRelease(MouseButton.Left);
                await runner.AwaitInputProcessed();
            }
            else
            {
                await DragSlotCardToBox(runner);
            }

            AssertThat(hand.IsOpen).OverrideFailureMessage($"{how} did not hold the card at once").IsTrue();
            await runner.SimulateFrames(TestFrames.SettleFrames);
        }
        finally
        {
            tree.ProcessFrame -= Read;
        }

        AssertThat(framesInTheBoxUnheld).OverrideFailureMessage("the card lay in the box before it was held").IsEqual(0);
        AssertThat(poses.Count).IsGreater(1);
        AssertThat(poses.Distinct().Count()).OverrideFailureMessage($"the held card or the eye moved after {how}: {string.Join("; ", poses.Distinct())}").IsEqual(1);

        void Read()
        {
            if (hand.IsOpen)
            {
                poses.Add((hand.Held!.GlobalTransform, hand.Camera.GlobalTransform));
            }
            else if (pulled && bench.Shop.Box.Count > 0)
            {
                framesInTheBoxUnheld++;
            }
        }
    }

    [TestCase]
    public async Task A_card_pulled_from_the_slot_and_let_go_elsewhere_goes_to_the_box_and_is_held_at_once()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        await StartAt.BracketScrewOut(runner);
        await ShowWholeBench(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("no view of the case shows the card in the slot");

        await DragCard(runner, from, BenchPoints.EmptyBench);

        AssertThat(hand.IsOpen).OverrideFailureMessage("the card pulled out was not picked up").IsTrue();
        AssertThat(bench.Shop.Box.Count).IsEqual(1);
    }

    [TestCase]
    public async Task A_card_dragged_out_of_the_box_to_the_bin_opens_nothing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        bench.Shop.Box.Put(Card.DeadVga);

        await DragBoxCardTo(runner, 0, BinPoint(runner));

        AssertThat(bench.Shop.Box.Count).OverrideFailureMessage("the card was not binned").IsEqual(0);
        AssertThat(hand.IsOpen).OverrideFailureMessage("a drag from the box opened the hand view").IsFalse();
    }

    [TestCase]
    public async Task A_click_on_the_card_in_its_slot_holds_nothing_and_says_it_has_to_come_out_first()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        await TakeCoverOff(runner);
        var at = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("no view of the case shows the card in the slot");

        await ClickAt(runner, at);

        AssertThat(hand.IsOpen).IsFalse();
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.MustComeOutFirst.Reason());
        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Fitted);
    }

    [TestCase]
    public async Task With_the_screwdriver_chosen_a_click_on_a_loose_card_holds_nothing_and_shows_the_tool_in_hand_message()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        var at = await BoughtCardPoint(runner);
        await ChooseScrewdriver(runner);

        await ClickAt(runner, at);

        AssertThat(hand.IsOpen).IsFalse();
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.ToolInHand.Reason());
    }

    [TestCase]
    public async Task A_plain_part_that_is_not_a_card_but_has_hand_view_is_held_through_the_same_view()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        await ShowWholeBench(runner);
        var part = new MeshInstance3D { Name = "PlainPart", Mesh = new BoxMesh { Size = PlainPartSize } };
        bench.Stage.AddChild(part);
        part.GlobalPosition = bench.RestCard.GlobalPosition;
        MakeViewable(part);
        part.GetMeta(ModelExtras.MetaKey).AsGodotDictionary()[ModelData.LabelKey] = PlainPartLabel;
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var at = await ShowPart(runner, part) ?? throw new System.InvalidOperationException("no view of the bench shows the plain part");

        await ClickAt(runner, at);

        AssertThat(hand.IsOpen).OverrideFailureMessage("the plain part was not picked up").IsTrue();
        AssertThat(hand.Original).IsEqual(part);
        AssertThat(hand.Held is MeshInstance3D).IsTrue();
        AssertThat(hand.HeldFrom).IsEqual(PartPlace.Bench);
    }

    // A left-drag of <delta> pixels that starts on the background corner the drag can run from within the frame; the part is turned about the screen's own axes.
    private static async Task TurnBy(ISceneRunner runner, Vector2 delta)
    {
        var edge = TestFrames.Size - new Vector2I(1, 1);
        var from = new Vector2(delta.X >= 0 ? EdgeInset : edge.X - EdgeInset, delta.Y >= 0 ? EdgeInset : edge.Y - EdgeInset);
        await Drag(runner, MouseButton.Left, from, from + delta);
    }

    // Chosen, not derived: how far in from the frame's edge a drag on the background starts, so that it is clear of the part and inside the frame.
    private const float EdgeInset = 5;

    // A key held down, or let go: the scene runner's own key simulation presses and lets go at once, which would not roll anything.
    private static void HoldKey(ISceneRunner runner, Key key, bool down) => runner.Scene().GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = down });

    private static double AngleToCamera(HandView hand, Vector3 side) => Mathf.RadToDeg((hand.Pivot.Basis * side).AngleTo(Vector3.Back));

    private static void AssertFaces(HandView hand, Vector3 side, string what) =>
        AssertThat(AngleToCamera(hand, side)).OverrideFailureMessage($"the {what} does not face the camera: it is {AngleToCamera(hand, side)} degrees off").IsLess(Tolerances.FacingDegrees);

    [TestCase]
    public async Task Left_drags_on_the_background_turn_the_held_card_so_that_its_chip_side_contacts_bracket_and_back_each_face_the_camera()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        await HoldBoughtCard(runner);
        AssertFaces(hand, ChipSide, "chip side, as it comes up,");

        await TurnBy(runner, Vector2.Up * QuarterTurnDrag);
        AssertFaces(hand, ContactEdge, "contact edge");
        await TurnBy(runner, Vector2.Down * QuarterTurnDrag);
        AssertFaces(hand, ChipSide, "chip side, turned back,");

        await TurnBy(runner, Vector2.Left * QuarterTurnDrag);
        AssertFaces(hand, BracketEnd, "bracket");
        await TurnBy(runner, Vector2.Right * QuarterTurnDrag);
        AssertFaces(hand, ChipSide, "chip side, turned back again,");

        await TurnBy(runner, Vector2.Right * HalfTurnDrag);
        AssertFaces(hand, BackSide, "back");
        AssertThat(hand.IsOpen).OverrideFailureMessage("a drag that began on the background put the card down").IsTrue();
    }

    [TestCase]
    public async Task A_left_drag_that_starts_on_the_card_turns_it_and_does_not_put_it_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        await HoldBoughtCard(runner);
        var middle = new Rect2(Vector2.Zero, TestFrames.Size).GetCenter();
        AssertThat(PartPicker.RayMeets(hand.Held!, hand.Camera.ProjectRayOrigin(middle), hand.Camera.ProjectRayNormal(middle))).OverrideFailureMessage("the middle of the frame is not on the card").IsTrue();

        await Drag(runner, MouseButton.Left, middle, middle + (Vector2.Left * QuarterTurnDrag));

        AssertThat(hand.IsOpen).OverrideFailureMessage("a drag that began on the card put it down").IsTrue();
        AssertFaces(hand, BracketEnd, "bracket");
    }

    [TestCase]
    public async Task Q_rolls_the_held_card_counterclockwise_and_E_clockwise_for_as_long_as_they_are_held_and_the_bench_does_not_move()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        var camera = CameraOf(runner);
        await HoldBoughtCard(runner);
        var benchBefore = camera.GlobalTransform;

        // counterclockwise, as seen: the card's top swings to the left of the picture
        HoldKey(runner, Key.Q, true);
        await runner.SimulateFrames(RollFrames);
        HoldKey(runner, Key.Q, false);
        await runner.SimulateFrames(1);
        var afterQ = (hand.Pivot.Basis * Vector3.Up).X;
        AssertThat(afterQ).OverrideFailureMessage($"Q did not roll the card counterclockwise: its top is at {afterQ}").IsLess(-RolledShare);
        AssertFaces(hand, ChipSide, "chip side, rolled,");

        var stopped = hand.Pivot.Basis;
        await runner.SimulateFrames(RollFrames);
        AssertThat(hand.Pivot.Basis).OverrideFailureMessage("the card went on rolling after Q was let go").IsEqual(stopped);

        HoldKey(runner, Key.E, true);
        await runner.SimulateFrames(RollFrames + RollFrames);
        HoldKey(runner, Key.E, false);
        await runner.SimulateFrames(1);
        AssertThat((hand.Pivot.Basis * Vector3.Up).X).OverrideFailureMessage("E did not roll the card clockwise").IsGreater(RolledShare);
        AssertThat(camera.GlobalTransform).OverrideFailureMessage("the bench's camera moved while the card was held").IsEqual(benchBefore);
    }

    [TestCase]
    public async Task A_right_drag_to_the_side_rolls_the_held_card_and_Z_brings_back_how_it_came_up()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        await HoldBoughtCard(runner);
        var turn = hand.Pivot.Basis;
        var eye = hand.Camera.Position;

        await Drag(runner, MouseButton.Right, BenchPoints.EmptyBench, BenchPoints.EmptyBench + (Vector2.Left * ZoomDrag));
        AssertThat((hand.Pivot.Basis * turn.Inverse() * Vector3.Up).X).OverrideFailureMessage("a right-drag to the left did not roll the card counterclockwise").IsLess(-RolledShare);
        AssertThat(hand.Camera.Position).OverrideFailureMessage("a right-drag to the side zoomed").IsEqual(eye);

        await Drag(runner, MouseButton.Right, BenchPoints.EmptyBench, BenchPoints.EmptyBench + (Vector2.Up * ZoomDrag));
        await TurnBy(runner, new Vector2(QuarterTurnDrag, 0));
        AssertThat(hand.Camera.Position).IsNotEqual(eye);

        runner.SimulateKeyPress(Key.Z);
        await runner.AwaitInputProcessed();
        AssertThat(hand.Pivot.Basis.IsEqualApprox(turn)).OverrideFailureMessage("Z did not bring back the turn the card came up with").IsTrue();
        AssertThat(hand.Camera.Position).OverrideFailureMessage("Z did not bring back the distance the card came up at").IsEqual(eye);
        AssertThat(hand.IsOpen).IsTrue();
    }

    [TestCase]
    public async Task While_a_card_is_dragged_out_of_its_slot_only_that_card_is_highlighted_whatever_the_pointer_passes_over()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var picker = PickerOf(runner);
        await StartAt.BracketScrewOut(runner);
        await ShowWholeBench(runner);
        var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card in the slot cannot be seen");
        var to = BoxPoint(runner);
        await LiftCard(runner, from);

        for (var step = 1; step <= DragSteps; step++)
        {
            runner.SimulateMouseMove(from.Lerp(to, (float)step / DragSteps));
            await runner.AwaitInputProcessed();
            await runner.SimulateFrames(TestFrames.SettleFrames);
            var hovered = picker.HoveredPart;
            AssertThat(hovered is not null && bench.CarriedCard.IsAncestorOf(hovered)).OverrideFailureMessage($"step {step}: {hovered?.Name ?? "nothing"} is highlighted, not the card being dragged").IsTrue();
        }

        await Release(runner);
        AssertThat(picker.Carried).IsNull();
    }

    // Chosen, not derived: stops along the drag from the slot to the box, enough to pass over the case, the bench and the box.
    private const int DragSteps = 12;

    [TestCase]
    public async Task The_wheel_plus_and_minus_and_a_right_drag_each_bring_the_held_card_nearer_and_further_and_the_bench_stays_as_it_was()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        var view = CameraOf(runner).View!;
        await HoldBoughtCard(runner);
        var benchDistance = view.Distance;
        runner.SetMousePosition(BenchPoints.EmptyBench);
        foreach (var (nearer, further, what) in new (System.Func<Task>, System.Func<Task>, string)[]
        {
            (async () => { runner.SimulateMouseButtonPress(MouseButton.WheelUp); await runner.AwaitInputProcessed(); },
                async () => { runner.SimulateMouseButtonPress(MouseButton.WheelDown); await runner.AwaitInputProcessed(); }, "the wheel"),
            (async () => { runner.SimulateKeyPress(Key.Plus); await runner.AwaitInputProcessed(); },
                async () => { runner.SimulateKeyPress(Key.Minus); await runner.AwaitInputProcessed(); }, "+ and -"),
            (() => Drag(runner, MouseButton.Right, BenchPoints.EmptyBench, BenchPoints.EmptyBench + (Vector2.Up * ZoomDrag)),
                () => Drag(runner, MouseButton.Right, BenchPoints.EmptyBench, BenchPoints.EmptyBench + (Vector2.Down * ZoomDrag)), "the right drag"),
        })
        {
            var start = hand.Camera.Position.Z;
            await nearer();
            var closer = hand.Camera.Position.Z;
            AssertThat(closer).OverrideFailureMessage($"{what} did not bring the card nearer").IsLess(start);
            await further();
            AssertThat(hand.Camera.Position.Z).OverrideFailureMessage($"{what} did not take the card further").IsGreater(closer);
        }

        AssertThat(view.Distance).OverrideFailureMessage("the bench's zoom changed while the card was held").IsEqual(benchDistance);
        AssertThat(hand.IsOpen).IsTrue();
    }

    [TestCase]
    public async Task From_where_it_comes_up_the_wheel_takes_the_card_further_and_at_the_furthest_it_is_still_larger_than_in_the_bench_s_start_view()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var atStartView = Area(ProjectedRect(CameraOf(runner), MeshBox(bench.RestCard)));
        hand.TakeUp(Nodes.Find<Node3D>(bench.RestCard, BodyName), PartPlace.Bench);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var start = hand.Camera.Position.Z;
        var startArea = Area(ProjectedRect(hand.Camera, MeshBox(hand.Held!)));

        runner.SimulateMouseButtonPress(MouseButton.WheelDown);
        await runner.AwaitInputProcessed();
        AssertThat(hand.Camera.Position.Z).OverrideFailureMessage("the wheel did not take the card further than where it came up").IsGreater(start);

        for (var i = 0; i < ManyNotches; i++)
        {
            runner.SimulateMouseButtonPress(MouseButton.WheelDown);
        }

        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var furthestArea = Area(ProjectedRect(hand.Camera, MeshBox(hand.Held!)));
        AssertThat(furthestArea).OverrideFailureMessage($"at the furthest the card ({furthestArea} px) is not larger than in the bench's start view ({atStartView} px)").IsGreater(atStartView);
        AssertThat(furthestArea).IsLess(startArea);
    }

    // Chosen, not derived: more wheel notches than carry the card from its start to the furthest.
    private const int ManyNotches = 40;

    [TestCase]
    public async Task Putting_the_card_down_after_turning_and_zooming_leaves_the_original_exactly_as_it_was()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        var body = await HoldBoughtCard(runner);
        var before = bench.RestCard.GlobalTransform;
        var bodyBefore = body.GlobalTransform;
        await TurnBy(runner, new Vector2(QuarterTurnDrag, -QuarterTurnDrag));
        runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        await runner.AwaitInputProcessed();

        await PressEscape(runner);

        AssertThat(hand.IsOpen).IsFalse();
        AssertThat(bench.RestCard.GlobalTransform).IsEqual(before);
        AssertThat(body.GlobalTransform).IsEqual(bodyBefore);
        AssertThat(IsOutOfView(body)).OverrideFailureMessage("the card is not back in the picture").IsFalse();
        AssertThat(bench.Shop.RestPlace.Card).IsNotNull();
    }

    [TestCase]
    public async Task Hovering_the_held_cards_chip_and_contacts_names_them_in_the_hud_label_and_outlines_them_without_a_tint()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        await HoldBoughtCard(runner);
        var held = hand.Held!;
        var outlines = Nodes.Find<Outlines>(hand.Viewport, "PartOutlines");

        foreach (var (part, label) in new[] { (GpuChipName, GpuChipLabel), (ContactsName, ContactsLabel) })
        {
            var mesh = Nodes.Find<MeshInstance3D>(held, part);
            runner.SimulateMouseMove(FacingPoint(hand.Camera, mesh));
            await runner.AwaitInputProcessed();
            await runner.SimulateFrames(TestFrames.SettleFrames);

            AssertThat(HudOf(runner).LabelVisible).OverrideFailureMessage($"{part} is not named").IsTrue();
            AssertThat(HudOf(runner).LabelText.Text).IsEqual(label);
            AssertThat(outlines.Highlighted).OverrideFailureMessage($"{part}'s edges are not outlined").IsEqual(mesh);
        }

        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(held, "*"))
        {
            AssertThat(mesh.MaterialOverlay).OverrideFailureMessage($"{mesh.Name} is tinted in the hand view").IsNull();
        }
    }

    [TestCase]
    public async Task On_the_bench_the_card_is_named_as_a_whole_even_where_its_parts_have_close_names()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await Click(runner, HudOf(runner).Stock.Take);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await ShowWholeBench(runner);
        var at = await ShowCard(runner, bench.RestCard) ?? throw new System.InvalidOperationException("the resting card cannot be seen");

        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(HudOf(runner).LabelText.Text).IsEqual(BenchCardLabel);
    }

    // The dead card held up from the parts box, as the click on a card in the box does.
    private static async Task<Node3D> HoldDeadCard(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        bench.Shop.Box.Put(Card.DeadVga);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var body = Nodes.Find<Node3D>(bench.BoxView.Cards[0], BodyName);
        HandViewOf(runner).TakeUp(body, PartPlace.Box);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        return body;
    }

    // Moves the pointer onto <mesh> of the held card and returns the name the HUD's label then shows (null when it shows none).
    private static async Task<string?> NameUnderPointer(ISceneRunner runner, MeshInstance3D mesh)
    {
        runner.SimulateMouseMove(FacingPoint(HandViewOf(runner).Camera, mesh));
        return await NameAtPointer(runner);
    }

    private static async Task<string?> NameAtPointer(ISceneRunner runner)
    {
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        return HudOf(runner).LabelVisible ? HudOf(runner).LabelText.Text : null;
    }

    [TestCase]
    public async Task Hovering_each_memory_chip_of_the_held_card_names_it_a_memory_chip()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await HoldBoughtCard(runner);
        var chips = Nodes.FindAll<MeshInstance3D>(HandViewOf(runner).Held!, MemoryChipPattern);
        AssertThat(chips.Count).OverrideFailureMessage("the card has not got its six memory chips as meshes of their own").IsEqual(MemoryChips);

        foreach (var chip in chips)
        {
            AssertThat(await NameUnderPointer(runner, chip)).OverrideFailureMessage($"{chip.Name} is not named").IsEqual(MemoryChipLabel);
        }
    }

    [TestCase]
    public async Task Hovering_the_burnt_patch_of_the_held_dead_card_names_the_graphics_chip_under_it_and_nothing_says_burnt()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await HoldDeadCard(runner);
        var scorch = Nodes.Find<MeshInstance3D>(HandViewOf(runner).Held!, ScorchName);
        AssertThat(scorch.Visible).OverrideFailureMessage("the dead card's patch is not drawn").IsTrue();

        var name = await NameUnderPointer(runner, scorch);

        AssertThat(name).IsEqual(GpuChipLabel);
    }

    [TestCase]
    public async Task Hovering_the_soot_beside_the_chip_of_the_held_dead_card_names_the_graphics_chip_and_the_working_card_has_no_soot_drawn()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await HoldDeadCard(runner);
        var hand = HandViewOf(runner);
        var soot = Nodes.Find<MeshInstance3D>(hand.Held!, SootName);
        AssertThat(soot.IsVisibleInTree()).OverrideFailureMessage("the dead card's soot is not drawn").IsTrue();
        var chip = hand.Camera.UnprojectPosition(OwnBox(Nodes.Find<MeshInstance3D>(hand.Held!, "gpu_chip")).GetCenter());

        // the soot's corner farthest from the chip: on the soot and on no other part
        var far = FaceCentres(hand.Camera, soot).OrderByDescending(at => at.DistanceTo(chip)).First();
        runner.SimulateMouseMove(far);

        AssertThat(await NameAtPointer(runner)).IsEqual(GpuChipLabel);
        hand.Close();
        await HoldBoughtCard(runner);
        AssertThat(Nodes.Find<MeshInstance3D>(hand.Held!, SootName).IsVisibleInTree()).OverrideFailureMessage("the working card shows soot").IsFalse();
    }

    private static System.Collections.Generic.IEnumerable<Vector2> FaceCentres(Camera3D camera, MeshInstance3D mesh)
    {
        var faces = mesh.Mesh.GetFaces();
        for (var i = 0; i + TriangleCorners <= faces.Length; i += TriangleCorners)
        {
            yield return camera.UnprojectPosition(mesh.GlobalTransform * ((faces[i] + faces[i + 1] + faces[i + TriangleCorners - 1]) / TriangleCorners));
        }
    }

    [TestCase]
    public async Task No_label_on_screen_in_the_hand_view_says_burnt_or_dead_over_every_part_of_the_dead_and_the_working_card()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var hand = HandViewOf(runner);
        foreach (var hold in new System.Func<ISceneRunner, Task<Node3D>>[] { HoldDeadCard, HoldBoughtCard })
        {
            await hold(runner);
            var seen = new System.Collections.Generic.List<string>();
            foreach (var mesh in Nodes.FindAll<MeshInstance3D>(hand.Held!, "*"))
            {
                if (FacingPointOrNull(hand.Camera, mesh) is { } at)
                {
                    runner.SimulateMouseMove(at);
                    seen.Add(await NameAtPointer(runner) ?? string.Empty);
                }

                seen.AddRange(ModelExtras.Of(mesh).Where(pair => pair.Key.StartsWith("label", System.StringComparison.Ordinal)).Select(pair => pair.Value?.ToString() ?? string.Empty));
            }

            seen.AddRange(Nodes.FindAll<Label>(hand, "*", atLeast: 0).Select(text => text.Text));
            seen.AddRange(Nodes.FindAll<Label>(HudOf(runner), "*", atLeast: 0).Where(text => text.IsVisibleInTree()).Select(text => text.Text));
            AssertThat(seen.Count(text => text.Length > 0)).OverrideFailureMessage("no label was read").IsGreater(0);
            foreach (var text in seen)
            {
                foreach (var word in ForbiddenWords)
                {
                    AssertThat(text.Contains(word, System.StringComparison.OrdinalIgnoreCase)).OverrideFailureMessage($"a label on screen says \"{text}\"").IsFalse();
                }
            }

            hand.Close();
            await runner.SimulateFrames(TestFrames.SettleFrames);
        }
    }

    // Everything of the shop a held part must leave alone, read from the real shop: the money, both cards, the box's cards in order, the slot, the machine and the cover.
    private static (int Money, IIsaCard? Resting, IIsaCard?[] Box, SlotState Slot, IIsaCard? Fitted, bool PoweredOn, bool Picture, int Screws, double Cover) ShopState(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var shop = bench.Shop;
        return (shop.Wallet.Money, shop.RestPlace.Card, Enumerable.Range(0, shop.Box.Count).Select(index => shop.Box.At(index) as IIsaCard).ToArray(), shop.Machine.SlotState(), shop.Machine.SlotCard(),
            shop.Machine.IsPoweredOn, shop.Machine.HasPicture, HudOf(runner).Tray.Tray.Count, bench.CoverControl.State.Position);
    }

    private static void AssertSameShop(ISceneRunner runner, (int Money, IIsaCard? Resting, IIsaCard?[] Box, SlotState Slot, IIsaCard? Fitted, bool PoweredOn, bool Picture, int Screws, double Cover) before, string when)
    {
        var after = ShopState(runner);
        AssertThat(after.Money).OverrideFailureMessage($"the money changed {when}").IsEqual(before.Money);
        AssertThat(ReferenceEquals(after.Resting, before.Resting)).OverrideFailureMessage($"the rest place's card changed {when}").IsTrue();
        AssertThat(after.Box.Length).OverrideFailureMessage($"the box's card count changed {when}").IsEqual(before.Box.Length);
        AssertThat(after.Box.Zip(before.Box).All(pair => ReferenceEquals(pair.First, pair.Second))).OverrideFailureMessage($"the box's cards changed {when}").IsTrue();
        AssertThat(after.Slot).OverrideFailureMessage($"the slot changed {when}").IsEqual(before.Slot);
        AssertThat(ReferenceEquals(after.Fitted, before.Fitted)).OverrideFailureMessage($"the slot's card changed {when}").IsTrue();
        AssertThat(after.PoweredOn).OverrideFailureMessage($"the machine's power changed {when}").IsEqual(before.PoweredOn);
        AssertThat(after.Picture).OverrideFailureMessage($"the monitor's picture changed {when}").IsEqual(before.Picture);
        AssertThat(after.Screws).OverrideFailureMessage($"the screws in the tray changed {when}").IsEqual(before.Screws);
        AssertThat(after.Cover).OverrideFailureMessage($"the cover moved {when}").IsEqual(before.Cover);
    }

    [TestCase(PartPlace.Bench)]
    [TestCase(PartPlace.Box)]
    public async Task Picking_a_card_up_turning_zooming_and_putting_it_down_leaves_the_shop_s_money_cards_box_slot_and_machine_as_they_were(PartPlace from)
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var hand = HandViewOf(runner);
        // one card on the bench and one in the box, read before either is picked up
        await Click(runner, HudOf(runner).Stock.Take);
        bench.Shop.Box.Put(Card.DeadVga);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var before = ShopState(runner);
        AssertThat(before.Resting).IsNotNull();
        AssertThat(before.Box.Length).IsEqual(1);

        var body = Nodes.Find<Node3D>(from == PartPlace.Bench ? bench.RestCard : bench.BoxView.Cards[0], BodyName);
        hand.TakeUp(body, from);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(hand.HeldFrom).IsEqual(from);
        AssertSameShop(runner, before, "when the card was picked up");
        await TurnBy(runner, new Vector2(QuarterTurnDrag, -QuarterTurnDrag));
        runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        await runner.AwaitInputProcessed();
        await Drag(runner, MouseButton.Right, BenchPoints.EmptyBench, BenchPoints.EmptyBench + (Vector2.Up * ZoomDrag));
        AssertSameShop(runner, before, "while the card was held, turned and zoomed");

        await PressEscape(runner);

        AssertThat(hand.IsOpen).IsFalse();
        AssertSameShop(runner, before, "once the card was put down");
        AssertThat(IsOutOfView(body)).OverrideFailureMessage("the card is not back in the picture").IsFalse();
    }

    // The same click twice, as the power switch's test does: with a card held it is the background's (it puts the card down and nothing behind it acts), and with nothing held it is the
    // part's, which shows that the point is on the part.
    private static async Task AssertBehindTheHeldCard(ISceneRunner runner, Vector2 at, Func<object> read, string what)
    {
        var hand = HandViewOf(runner);
        AssertThat(hand.IsOpen).IsTrue();
        AssertThat(PartPicker.RayMeets(hand.Held!, hand.Camera.ProjectRayOrigin(at), hand.Camera.ProjectRayNormal(at))).OverrideFailureMessage($"the point for {what} is on the held card").IsFalse();
        var before = read();

        await ClickAt(runner, at);
        AssertThat(read()).OverrideFailureMessage($"the click reached {what} behind the held card").IsEqual(before);

        AssertThat(hand.IsOpen).OverrideFailureMessage("the click on the background did not put the card down").IsFalse();
        // the pointer has not moved: the second click must work from where the first one was
        await ClickAt(runner, at);
        AssertThat(read()).OverrideFailureMessage($"the point was not {what}: the same click with nothing held changed nothing").IsNotEqual(before);
    }

    [TestCase]
    public async Task While_a_card_is_held_a_click_where_a_hidden_panel_s_button_is_does_not_press_it_and_does_once_it_is_put_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        // read once the panels have been laid out: before that the button is not yet where the player sees it
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var take = HudOf(runner).Stock.Take.GetGlobalRect().GetCenter();
        await HoldDeadCard(runner);
        AssertThat(HudOf(runner).PanelsShown).IsFalse();

        await AssertBehindTheHeldCard(runner, take, () => (bench.Shop.Wallet.Money, bench.Shop.RestPlace.Card), "the stock panel's Take button");
    }

    [TestCase]
    public async Task While_a_card_is_held_a_drag_that_starts_where_the_cover_is_does_not_move_or_shake_it_and_does_once_it_is_put_down()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var cover = bench.CoverControl;
        await Click(runner, HudOf(runner).Stock.Take);
        await ShowPart(runner, cover.Cover);
        var camera = CameraOf(runner);
        var clear = HudOf(runner).Toolbar.GetGlobalRect().Grow(BenchHelpers.ToolbarClearance);
        var candidates = TriangleCentres(cover.Cover).Where(centre => !camera.IsPositionBehind(centre)).Select(camera.UnprojectPosition)
            .Where(point => new Rect2(Vector2.Zero, TestFrames.Size).HasPoint(point) && !clear.HasPoint(point) && !HudOf(runner).Ticket.GetGlobalRect().Grow(BenchHelpers.ToolbarClearance).HasPoint(point)
                && PickerOf(runner).PickAt(point, out _) is { } found && (found == cover.Cover || cover.Cover.IsAncestorOf(found))).ToList();
        var hand = HandViewOf(runner);
        hand.TakeUp(Nodes.Find<Node3D>(bench.RestCard, BodyName), PartPlace.Bench);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        // a point where the cover is and the held card is not: the case cannot be turned while the card is held, so it is chosen from those the cover has now
        var at = candidates.FirstOrDefault(point => !PartPicker.RayMeets(hand.Held!, hand.Camera.ProjectRayOrigin(point), hand.Camera.ProjectRayNormal(point)));
        AssertThat(candidates.Count).OverrideFailureMessage("the cover cannot be seen").IsGreater(0);
        AssertThat(at).OverrideFailureMessage("every point of the cover is behind the held card").IsNotEqual(default(Vector2));
        var home = cover.State.Position;

        // a click, and a press and drag along the rails: the cover's own gesture, which with its screws in shakes it
        await ClickAt(runner, at);
        AssertThat(hand.IsOpen).IsFalse();
        hand.TakeUp(Nodes.Find<Node3D>(bench.RestCard, BodyName), PartPlace.Bench);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await Drag(runner, MouseButton.Left, at, at + (CoverHelpers.RailsOnScreen(runner).Direction * BackgroundDrag));
        AssertThat(cover.ShakeCount).OverrideFailureMessage("the drag reached the cover behind the held card").IsEqual(0);
        AssertThat(cover.State.Position).IsEqual(home);
        AssertThat(hand.IsOpen).OverrideFailureMessage("the drag put the card down").IsTrue();

        hand.Close();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await Drag(runner, MouseButton.Left, at, at + (CoverHelpers.RailsOnScreen(runner).Direction * BackgroundDrag));
        AssertThat(cover.ShakeCount).OverrideFailureMessage("the point was not the cover: the same drag with nothing held did not shake it").IsGreater(0);
    }

    // Each of these real drags is one the pick-up rule must not take for a pick-up (R7): the hand view stays shut, and the part has gone where the drag took it.
    [TestCase("a card from the bench to the slot")]
    [TestCase("the card in the slot to the bin")]
    [TestCase("the card in the slot back to the slot")]
    [TestCase("a card from the box to the slot")]
    [TestCase("a card from the box to the bin")]
    [TestCase("a card from the box back to the box")]
    public async Task No_other_drag_than_one_that_pulls_the_card_into_the_box_opens_the_hand_view(string drag)
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var machine = bench.Shop.Machine;
        await StartAt.BracketScrewOut(runner);
        switch (drag)
        {
            case "a card from the bench to the slot":
                await BinTheSlotCard(runner);
                await FitBoughtCard(runner);
                AssertThat(machine.SlotState()).OverrideFailureMessage("the card did not reach the slot").IsEqual(SlotState.Seated);
                break;
            case "the card in the slot to the bin":
                await BinTheSlotCard(runner);
                AssertThat(machine.SlotCard()).OverrideFailureMessage("the card was not binned").IsNull();
                break;
            case "the card in the slot back to the slot":
                var from = await ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("no view of the case shows the card in the slot");
                await DragCard(runner, from, SlotPoint(runner));
                AssertThat(machine.SlotState()).IsEqual(SlotState.Seated);
                AssertThat(machine.SlotCard()).IsNotNull();
                break;
            default:
                await DragSlotCardToBoxAndPutDown(runner);
                AssertThat(bench.Shop.Box.Count).IsEqual(1);
                await DragBoxCardTo(runner, 0, drag switch
                {
                    "a card from the box to the slot" => SlotPoint(runner),
                    "a card from the box to the bin" => BinPoint(runner),
                    _ => BoxPoint(runner),
                });
                AssertThat(bench.Shop.Box.Count).OverrideFailureMessage("the card did not go where the drag took it").IsEqual(drag.EndsWith("box", System.StringComparison.Ordinal) ? 1 : 0);
                break;
        }

        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage($"the drag of {drag} opened the hand view").IsFalse();
    }
}
