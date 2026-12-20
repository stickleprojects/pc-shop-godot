using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;
using PcShop.Game.Chassis;
using PcShop.Game.Display;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.BenchPoints;

namespace PcShop.Tests.Chassis;

/// <summary>R12, R16, R17 (AC15, AC20, AC21): the screwdriver undoes a screw by holding, a drag on empty space still turns the view, and the screws sit at the model's points.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ScrewsTest
{
    // How far through a hold a screw must be to count as well on the way, in progress (0 is in, 1 is out): past
    // BenchPoints.EarlyHoldShare, still short of out.
    private const double LaterProgress = 0.6;

    // Chosen, not derived: how far through a hold the button is let go, in progress, and the least that must then be kept.
    private const double ReleaseAtProgress = 0.5;

    // Chosen, not derived: how far the pointer is dragged on empty bench, and how far a drag that starts on a screw goes, in pixels.
    private const float EmptyDragPixels = 50;
    private static readonly Vector2 DragFromScrew = new(50, 20);

    // Where the point of the fixture model is moved to, in metres, from where the model has it.
    private static readonly Vector3 PointMoved = new(0.03f, -0.02f, 0);

    // The first screw point of the case, by the name the model gives it.
    private const string FirstPointName = "screw.M3.01";

    // The screws taken out together in the falling test: the first and the second.
    private const int ScrewsTaken = 2;

    private static ScrewView ViewOf(Node3D screw) => Nodes.ScrewViewOf(screw);

    private static bool IsPartOf(Node? part, Node3D screw) => part is not null && (part == screw || screw.IsAncestorOf(part));

    private static Hud Hud(ISceneRunner runner) => HudOf(runner);

    private static async Task<(Node3D Screw, Vector2 At)> ChooseAndFind(ISceneRunner runner, int index = 0)
    {
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var screw = Screws(runner)[index];
        var at = await ShowScrew(runner, screw);
        AssertThat(at is not null).IsTrue();
        return (screw, at!.Value);
    }

    // As a real hand does: the pointer arrives (so the game knows what is under it), then the button goes down.
    private static async Task Press(ISceneRunner runner, Vector2 at)
    {
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    [TestCase]
    public void The_configured_hold_is_within_the_allowed_range_and_the_default_by_default()
    {
        var hold = (double)ProjectSettings.GetSetting(ScrewState.HoldSetting);
        AssertThat(hold).IsEqual(ScrewState.DefaultHoldSeconds);
        AssertThat(ScrewState.ParseHold(hold).IsValid).IsTrue();
        AssertThat(hold >= ScrewState.MinHoldSeconds && hold <= ScrewState.MaxHoldSeconds).IsTrue();
    }

    [TestCase]
    public async Task With_the_screwdriver_a_hold_turns_and_withdraws_the_screw_and_a_full_hold_drops_it_in_the_tray()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var (screw, at) = await ChooseAndFind(runner);
        var view = ViewOf(screw);
        var home = screw.Position;
        var tray = Hud(runner).Tray;
        AssertThat(tray.Tray.Count).IsEqual(0);

        var holdTimeout = TestTimings.Beyond(Bench.HoldSeconds());
        await Press(runner, at);
        await Wait.Until(runner, () => view.State.Progress >= BenchPoints.EarlyHoldShare, holdTimeout, "the screw to be part way through its hold");
        var early = (view.State.Turns, view.State.Withdrawal, screw.Position, screw.Basis);
        AssertThat(early.Turns).IsGreater(0.0);
        AssertThat(view.State.IsOut).IsFalse();
        // what is drawn follows the state: the node turned and moved
        AssertThat(screw.Position.DistanceTo(home)).IsGreater(0f);
        AssertThat(screw.Basis.IsEqualApprox(Basis.Identity)).IsFalse();
        // and it moved out of the case, not into it: further from the case's middle
        AssertThat(screw.Position.Z).IsLess(home.Z);

        await Wait.Until(runner, () => view.State.Progress >= LaterProgress, holdTimeout, "the screw to be further through its hold");
        AssertThat(view.State.Turns).IsGreater(early.Turns);
        AssertThat(view.State.Withdrawal).IsGreater(early.Withdrawal);
        AssertThat(view.State.IsOut).IsFalse();
        AssertThat(tray.Tray.Count).IsEqual(0);

        await Wait.Until(runner, () => view.State.IsOut, holdTimeout, "the screw to come out at the end of the hold");
        // it falls to the tray first, then is gone and counted
        await Wait.Until(runner, () => tray.Tray.Count == 1, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the screw to land in the tray");
        AssertThat(screw.Visible).IsFalse();
        AssertThat(tray.Tray.Count).IsEqual(1);
        AssertThat(tray.Text.Text).IsEqual("Tray: 1");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    // At the normal clock: it looks at the screw part way through its short fall, which one slow frame of a faster clock skips right over.
    [TestCase]
    public async Task A_screw_that_comes_out_falls_from_its_hole_to_the_tray_and_is_counted_only_when_it_lands()
    {
        TestClock.AssertNormal();
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var screw = Screws(runner)[0];
        var view = ViewOf(screw);
        var tray = Hud(runner).Tray;
        var camera = CameraOf(runner);
        var fallTimeout = TestTimings.Beyond(ScrewDrop.DefaultSeconds);

        view.State.Hold(ScrewState.MaxHoldSeconds);
        view.Apply();
        AssertThat(view.State.IsOut).IsTrue();
        AssertThat(view.IsDropping).IsTrue();
        AssertThat(screw.Visible).IsTrue();
        var start = screw.GlobalPosition;
        var target = tray.GetGlobalRect().GetCenter();
        var startDistance = camera.UnprojectPosition(start).DistanceTo(target);

        // part way: it has left the hole towards the tray, and the tray has not counted it yet
        await Wait.Until(runner, () => screw.GlobalPosition.DistanceTo(start) > Tolerances.Moved, fallTimeout, "the screw to leave its hole");
        AssertThat(view.IsDropping).IsTrue();
        AssertThat(screw.Visible).IsTrue();
        AssertThat(camera.UnprojectPosition(screw.GlobalPosition).DistanceTo(target)).IsLess(startDistance);
        AssertThat(tray.Tray.Count).IsEqual(0);

        // landed: the count goes up and the screw is gone
        await Wait.Until(runner, () => tray.Tray.Count == 1, fallTimeout, "the screw to land in the tray");
        AssertThat(view.IsDropping).IsFalse();
        AssertThat(screw.Visible).IsFalse();
        AssertThat(tray.Tray.Count).IsEqual(1);
        AssertThat(tray.Text.Text).IsEqual("Tray: 1");
    }

    [TestCase]
    public async Task While_a_screw_is_falling_the_next_screw_can_start_and_the_count_follows_each_landing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var screws = Screws(runner);
        var tray = Hud(runner).Tray;
        var first = ViewOf(screws[0]);
        var second = ViewOf(screws[1]);

        first.State.Hold(ScrewState.MaxHoldSeconds);
        first.Apply();
        second.State.Hold(Bench.HoldSeconds() * PartialHoldShare);
        second.Apply();
        AssertThat(first.IsDropping).IsTrue();
        AssertThat(second.IsDropping).IsFalse();
        // the state does not break: the second goes on from where it was
        second.State.Hold(ScrewState.MaxHoldSeconds);
        second.Apply();
        await Wait.Until(runner, () => tray.Tray.Count == ScrewsTaken, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "both screws to land in the tray");
        AssertThat(second.State.IsOut).IsTrue();
        AssertThat(first.IsDropping).IsFalse();
        AssertThat(second.IsDropping).IsFalse();
    }

    [TestCase]
    public async Task A_half_hold_keeps_its_progress_and_a_further_hold_of_the_rest_finishes_it()
    {
        TestClock.AssertNormal();
        using var runner = SceneRunners.Load(MainScene);
        var (screw, at) = await ChooseAndFind(runner);
        var view = ViewOf(screw);

        var holdTimeout = TestTimings.Beyond(Bench.HoldSeconds());
        await Press(runner, at);
        await Wait.Until(runner, () => view.State.Progress >= ReleaseAtProgress, holdTimeout, "the screw to be part way through its hold");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var kept = view.State.Progress;
        AssertThat(kept).IsGreaterEqual(ReleaseAtProgress);
        AssertThat(view.State.IsOut).IsFalse();

        // letting go does not undo it, and nothing advances without the button
        await PassHold(runner, "a hold's time with the button up");
        AssertThat(view.State.Progress).IsEqual(kept);
        AssertThat(Hud(runner).Tray.Tray.Count).IsEqual(0);

        // the rest of the hold, with the screw where it is now
        var again = await ShowScrew(runner, screw);
        AssertThat(again is not null).IsTrue();
        await Press(runner, again!.Value);
        await Wait.Until(runner, () => view.State.Progress > kept, holdTimeout, "the screw to go on from where it was");
        await Wait.Until(runner, () => view.State.IsOut, holdTimeout, "the rest of the hold to take the screw out");
        await Wait.Until(runner, () => Hud(runner).Tray.Tray.Count == 1, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the screw to land in the tray");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    [TestCase]
    public async Task While_a_screw_is_held_it_stays_highlighted_and_named_wherever_the_pointer_goes()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var (screw, at) = await ChooseAndFind(runner);
        var picker = PickerOf(runner);
        var hud = Hud(runner);

        await Press(runner, at);
        await Wait.Until(runner, () => IsPartOf(picker.HoveredPart, screw), TestTimings.Beyond(Bench.HoldSeconds()), "the held screw to be hovered");
        AssertThat(picker.HoveredLabel).IsEqual("Screw");

        // the pointer moves onto the cover, which the backing-out screw also leaves it over
        var cover = BenchOf(runner).CoverControl.Cover;
        var onCover = PointOn(runner, cover);
        AssertThat(onCover is not null).IsTrue();
        runner.SimulateMouseMove(onCover!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var under = picker.PickAt(onCover.Value, out _);
        AssertThat(under is not null && (under == cover || cover.IsAncestorOf(under))).IsTrue();
        AssertThat(IsPartOf(picker.HoveredPart, screw)).IsTrue();
        AssertThat(hud.LabelVisible).IsTrue();
        AssertThat(hud.LabelText.Text).IsEqual("Screw");
        AssertThat(Nodes.FindAll<MeshInstance3D>(cover, "*").All(m => m.MaterialOverlay is null)).IsTrue();
        AssertThat(Nodes.FindAll<MeshInstance3D>(screw, "*").All(m => m.MaterialOverlay is not null)).IsTrue();

        // and again with the pointer on empty bench
        runner.SimulateMouseMove(BenchPoints.EmptyBench);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        AssertThat(IsPartOf(picker.HoveredPart, screw)).IsTrue();
        AssertThat(hud.LabelVisible).IsTrue();

        // when the hold ends the normal pick comes back: nothing under the pointer, so nothing is lit
        await Wait.Until(runner, () => ViewOf(screw).State.IsOut, TestTimings.Beyond(Bench.HoldSeconds()), "the hold to take the screw out");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        AssertThat(ViewOf(screw).State.IsOut).IsTrue();
        AssertThat(picker.Pinned).IsNull();
        AssertThat(picker.HoveredPart).IsNull();
        AssertThat(hud.LabelVisible).IsFalse();
    }

    [TestCase]
    public async Task With_no_tool_a_hold_on_a_screw_does_nothing()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var screw = Screws(runner)[0];
        var at = await ShowScrew(runner, screw);
        AssertThat(at is not null).IsTrue();
        AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(Tool.Hand);
        var home = screw.Position;

        await Press(runner, at!.Value);
        await PassHold(runner, "a full hold on a screw with no tool chosen");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        AssertThat(ViewOf(screw).State.Progress).IsEqual(0.0);
        AssertThat(screw.Position).IsEqual(home);
        AssertThat(screw.Visible).IsTrue();
        AssertThat(Hud(runner).Tray.Tray.Count).IsEqual(0);
    }

    [TestCase]
    public async Task DragEmptyTurns()
    {
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await ChooseScrewdriver(runner);
        var camera = CameraOf(runner);
        var yaw = camera.View!.Yaw;

        // empty bench, bottom left
        await Drag(runner, MouseButton.Left, BenchPoints.EmptyBench, BenchPoints.EmptyBench + new Vector2(EmptyDragPixels, 0));
        AssertThat(camera.View!.Yaw).IsNotEqual(yaw);
        await runner.SimulateFrames(TestFrames.SettleFrames);

        // a drag that starts on a screw leaves the view alone
        var screw = Screws(runner)[0];
        var at = await ShowScrew(runner, screw);
        AssertThat(at is not null).IsTrue();
        var before = camera.View!.Yaw;
        var elevation = camera.View.Elevation;
        await Drag(runner, MouseButton.Left, at!.Value, at.Value + DragFromScrew);
        AssertThat(camera.View!.Yaw).IsEqual(before);
        AssertThat(camera.View.Elevation).IsEqual(elevation);
    }

    private static List<(string Name, Vector3 Local)> ModelPoints()
    {
        using var json = ModelFiles.ReadJson("res://assets/parts/base/case/at-desktop/model.glb");
        var points = new List<(string, Vector3)>();
        foreach (var node in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            var name = node.GetProperty("name").GetString()!;
            if (name.StartsWith("screw.M3.", System.StringComparison.Ordinal))
            {
                var t = node.GetProperty("translation").EnumerateArray().Select(v => v.GetSingle()).ToArray();
                points.Add((name, new Vector3(t[0], t[1], t[^1])));
            }
        }

        return points.OrderBy(p => p.Item1).ToList();
    }

    [TestCase]
    public async Task PointsFromModel()
    {
        var points = ModelPoints();
        AssertThat(points.Count).IsEqual(BenchPoints.ScrewsOnCase);
        AssertThat(points.Select(p => p.Name).First()).IsEqual(FirstPointName);

        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var screws = Screws(runner);
        AssertThat(screws.Count).IsEqual(BenchPoints.ScrewsOnCase);
        var body = BenchOf(runner).CaseBody;
        foreach (var (name, local) in points)
        {
            // the screw whose point carries this name sits where the model says (in the case's own frame)
            var screw = screws.Single(s => s.GetParent().Name == ModelNames.ToGodotName(name));
            var found = body.ToLocal(screw.GlobalPosition);
            AssertThat(found.DistanceTo(local)).IsLess(Tolerances.Computed);
        }
    }

    // The case is placed by the assembly when the scene starts (not part of the scene file), so the point is moved in the placed case: its screw is the point's child and goes with it.
    [TestCase]
    public async Task A_moved_point_in_a_fixture_model_moves_its_screw()
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var main = GD.Load<PackedScene>(MainScene).Instantiate<Bench>();
        root.AddChild(main);
        try
        {
            await root.GetTree().ToSignal(root.GetTree(), SceneTree.SignalName.ProcessFrame);
            var point = Nodes.Find<Node3D>(main.CaseBody, ModelNames.ToGodotName("screw.M3.03"));
            var moved = point.Position + PointMoved;
            point.Position = moved;
            var screw = Nodes.FindAll<Node3D>(main.CaseBody, "Screw")
                .Single(s => s.GetParent() == point);
            AssertThat(main.CaseBody.ToLocal(screw.GlobalPosition).DistanceTo(moved)).IsLess(Tolerances.Computed);
            // and the others are still there, one at each point
            AssertThat(Nodes.FindAll<Node3D>(main.CaseBody, "Screw").Count(s => s.IsInGroup(Bench.ScrewGroup))).IsEqual(BenchPoints.ScrewsOnCase);
        }
        finally
        {
            root.RemoveChild(main);
            main.Free();
        }
    }

    // 0019 review: the cover's screws are the case model's own points. A part in the machine with a point named like them (the twin fan's screw.M3.01) gets no cover screw.
    [TestCase]
    public async Task A_part_with_a_point_named_like_a_cover_screws_gets_no_cover_screw()
    {
        using var libraries = PartsPaths.WithTestLibrary();
        using var job = ShopDataPath.Use(PartsPaths.TwinJobFile);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(Screws(runner).Count).IsEqual(BenchPoints.ScrewsOnCase);
    }
}
