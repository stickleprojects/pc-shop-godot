using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>R12, R16, R17 (AC15, AC20, AC21): the screwdriver undoes a screw by holding, a drag on empty space still turns the view, and the screws sit at the model's points.</summary>
[TestSuite]
[RequireGodotRuntime]
public class ScrewsTest
{
    private static ScrewView ViewOf(Node3D screw) => ScrewView.Of(screw)!;

    private static bool IsPartOf(Node? part, Node3D screw) => part is not null && (part == screw || screw.IsAncestorOf(part));

    private static Hud Hud(ISceneRunner runner) => HudOf(runner);

    private static async Task<(Node3D Screw, Vector2 At)> ChooseAndFind(ISceneRunner runner, int index = 0)
    {
        await runner.SimulateFrames(3);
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
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    [TestCase]
    public void The_configured_hold_is_between_0_8_and_1_2_seconds_and_1_second_by_default()
    {
        var hold = (double)ProjectSettings.GetSetting(ScrewState.HoldSetting);
        AssertThat(hold).IsEqual(1.0);
        AssertThat(ScrewState.ParseHold(hold).IsValid).IsTrue();
        AssertThat(hold >= 0.8 && hold <= 1.2).IsTrue();
    }

    [TestCase]
    public async Task With_the_screwdriver_a_hold_turns_and_withdraws_the_screw_and_a_full_hold_drops_it_in_the_tray()
    {
        var runner = ISceneRunner.Load(MainScene);
        var (screw, at) = await ChooseAndFind(runner);
        var view = ViewOf(screw);
        var home = screw.Position;
        var tray = Hud(runner).Tray;
        AssertThat(tray.Tray.Count).IsEqual(0);

        await Press(runner, at);
        await runner.AwaitMillis(350);
        var early = (view.State.Turns, view.State.Withdrawal, screw.Position, screw.Basis);
        AssertThat(early.Turns).IsGreater(0.0);
        AssertThat(view.State.IsOut).IsFalse();
        // what is drawn follows the state: the node turned and moved
        AssertThat(screw.Position.DistanceTo(home)).IsGreater(0.0005f);
        AssertThat(screw.Basis.IsEqualApprox(Basis.Identity)).IsFalse();
        // and it moved out of the case, not into it: further from the case's middle
        AssertThat(screw.Position.Z).IsLess(home.Z);

        await runner.AwaitMillis(350);
        AssertThat(view.State.Turns).IsGreater(early.Turns);
        AssertThat(view.State.Withdrawal).IsGreater(early.Withdrawal);
        AssertThat(view.State.IsOut).IsFalse();
        AssertThat(tray.Tray.Count).IsEqual(0);

        await runner.AwaitMillis(600);
        AssertThat(view.State.IsOut).IsTrue();
        // it falls to the tray first, then is gone and counted
        await runner.AwaitMillis(500);
        AssertThat(screw.Visible).IsFalse();
        AssertThat(tray.Tray.Count).IsEqual(1);
        AssertThat(tray.Text.Text).IsEqual("Tray: 1");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    [TestCase]
    public async Task A_screw_that_comes_out_falls_from_its_hole_to_the_tray_and_is_counted_only_when_it_lands()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var screw = Screws(runner)[0];
        var view = ViewOf(screw);
        var tray = Hud(runner).Tray;
        var camera = CameraOf(runner);

        view.State.Hold(10);
        view.Apply();
        AssertThat(view.State.IsOut).IsTrue();
        AssertThat(view.IsDropping).IsTrue();
        AssertThat(screw.Visible).IsTrue();
        var start = screw.GlobalPosition;
        var target = tray.GetGlobalRect().GetCenter();
        var startDistance = camera.UnprojectPosition(start).DistanceTo(target);

        // part way: it has left the hole towards the tray, and the tray has not counted it yet
        await runner.AwaitMillis(250);
        AssertThat(view.IsDropping).IsTrue();
        AssertThat(screw.Visible).IsTrue();
        AssertThat(screw.GlobalPosition.DistanceTo(start)).IsGreater(0.01f);
        AssertThat(camera.UnprojectPosition(screw.GlobalPosition).DistanceTo(target)).IsLess(startDistance);
        AssertThat(tray.Tray.Count).IsEqual(0);

        // landed: the count goes up and the screw is gone
        await runner.AwaitMillis(500);
        AssertThat(view.IsDropping).IsFalse();
        AssertThat(screw.Visible).IsFalse();
        AssertThat(tray.Tray.Count).IsEqual(1);
        AssertThat(tray.Text.Text).IsEqual("Tray: 1");
    }

    [TestCase]
    public async Task While_a_screw_is_falling_the_next_screw_can_start_and_the_count_follows_each_landing()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var screws = Screws(runner);
        var tray = Hud(runner).Tray;
        var first = ViewOf(screws[0]);
        var second = ViewOf(screws[1]);

        first.State.Hold(10);
        first.Apply();
        second.State.Hold(0.5);
        second.Apply();
        AssertThat(first.IsDropping).IsTrue();
        AssertThat(second.IsDropping).IsFalse();
        // the state does not break: the second goes on from where it was
        second.State.Hold(10);
        second.Apply();
        await runner.AwaitMillis(800);
        AssertThat(second.State.IsOut).IsTrue();
        AssertThat(tray.Tray.Count).IsEqual(2);
        AssertThat(first.IsDropping).IsFalse();
        AssertThat(second.IsDropping).IsFalse();
    }

    [TestCase]
    public async Task A_half_hold_keeps_its_progress_and_a_further_hold_of_the_rest_finishes_it()
    {
        var runner = ISceneRunner.Load(MainScene);
        var (screw, at) = await ChooseAndFind(runner);
        var view = ViewOf(screw);

        await Press(runner, at);
        await runner.AwaitMillis(500);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        var kept = view.State.Progress;
        AssertThat(kept).IsGreater(0.2);
        AssertThat(kept).IsLess(0.9);

        // letting go does not undo it, and nothing advances without the button
        await runner.AwaitMillis(300);
        AssertThat(view.State.Progress).IsEqual(kept);
        AssertThat(Hud(runner).Tray.Tray.Count).IsEqual(0);

        // the rest of the hold, with the screw where it is now
        var again = await ShowScrew(runner, screw);
        AssertThat(again is not null).IsTrue();
        await Press(runner, again!.Value);
        await runner.AwaitMillis(300);
        AssertThat(view.State.Progress).IsGreater(kept);
        await runner.AwaitMillis((uint)(1000 - (int)(kept * 1000) + 300));
        AssertThat(view.State.IsOut).IsTrue();
        await runner.AwaitMillis(500);
        AssertThat(Hud(runner).Tray.Tray.Count).IsEqual(1);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    [TestCase]
    public async Task While_a_screw_is_held_it_stays_highlighted_and_named_wherever_the_pointer_goes()
    {
        var runner = ISceneRunner.Load(MainScene);
        var (screw, at) = await ChooseAndFind(runner);
        var picker = PickerOf(runner);
        var hud = Hud(runner);

        await Press(runner, at);
        await runner.AwaitMillis(300);
        AssertThat(IsPartOf(picker.HoveredPart, screw)).IsTrue();
        AssertThat(picker.HoveredLabel).IsEqual("Screw");

        // the pointer moves onto the cover, which the backing-out screw also leaves it over
        var cover = BenchOf(runner).CoverControl.Cover;
        var onCover = PointOn(runner, cover);
        AssertThat(onCover is not null).IsTrue();
        runner.SimulateMouseMove(onCover!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(3);
        var under = picker.PickAt(onCover.Value, out _);
        AssertThat(under is not null && (under == cover || cover.IsAncestorOf(under))).IsTrue();
        AssertThat(IsPartOf(picker.HoveredPart, screw)).IsTrue();
        AssertThat(hud.LabelVisible).IsTrue();
        AssertThat(hud.LabelText.Text).IsEqual("Screw");
        AssertThat(cover.FindChildren("*", "MeshInstance3D", true, false).All(m => ((MeshInstance3D)m).MaterialOverlay is null)).IsTrue();
        AssertThat(screw.FindChildren("*", "MeshInstance3D", true, false).All(m => ((MeshInstance3D)m).MaterialOverlay is not null)).IsTrue();

        // and again with the pointer on empty bench
        runner.SimulateMouseMove(new Vector2(4, 475));
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(3);
        AssertThat(IsPartOf(picker.HoveredPart, screw)).IsTrue();
        AssertThat(hud.LabelVisible).IsTrue();

        // when the hold ends the normal pick comes back: nothing under the pointer, so nothing is lit
        await runner.AwaitMillis(1000);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(3);
        AssertThat(ViewOf(screw).State.IsOut).IsTrue();
        AssertThat(picker.Pinned).IsNull();
        AssertThat(picker.HoveredPart).IsNull();
        AssertThat(hud.LabelVisible).IsFalse();
    }

    [TestCase]
    public async Task With_no_tool_a_hold_on_a_screw_does_nothing()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var screw = Screws(runner)[0];
        var at = await ShowScrew(runner, screw);
        AssertThat(at is not null).IsTrue();
        AssertThat(HudOf(runner).Toolbar.State.Selected).IsEqual(Tool.None);
        var home = screw.Position;

        await Press(runner, at!.Value);
        await runner.AwaitMillis(1100);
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
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        await ChooseScrewdriver(runner);
        var camera = CameraOf(runner);
        var yaw = camera.View!.Yaw;

        // empty bench, bottom left
        await Drag(runner, MouseButton.Left, new Vector2(4, 475), new Vector2(54, 475));
        AssertThat(camera.View!.Yaw).IsNotEqual(yaw);
        await runner.SimulateFrames(2);

        // a drag that starts on a screw leaves the view alone
        var screw = Screws(runner)[0];
        var at = await ShowScrew(runner, screw);
        AssertThat(at is not null).IsTrue();
        var before = camera.View!.Yaw;
        var elevation = camera.View.Elevation;
        await Drag(runner, MouseButton.Left, at!.Value, at.Value + new Vector2(50, 20));
        AssertThat(camera.View!.Yaw).IsEqual(before);
        AssertThat(camera.View.Elevation).IsEqual(elevation);
    }

    private static List<(string Name, Vector3 Local)> ModelPoints()
    {
        var bytes = File.ReadAllBytes(ProjectSettings.GlobalizePath("res://assets/models/case_at_desktop.glb"));
        var length = (int)System.BitConverter.ToUInt32(bytes, 12);
        using var json = JsonDocument.Parse(new System.ReadOnlyMemory<byte>(bytes, 20, length));
        var points = new List<(string, Vector3)>();
        foreach (var node in json.RootElement.GetProperty("nodes").EnumerateArray())
        {
            var name = node.GetProperty("name").GetString()!;
            if (name.StartsWith("screw.M3.", System.StringComparison.Ordinal))
            {
                var t = node.GetProperty("translation").EnumerateArray().Select(v => v.GetSingle()).ToArray();
                points.Add((name, new Vector3(t[0], t[1], t[2])));
            }
        }

        return points.OrderBy(p => p.Item1).ToList();
    }

    [TestCase]
    public async Task PointsFromModel()
    {
        var points = ModelPoints();
        AssertThat(points.Count).IsEqual(5);
        AssertThat(points.Select(p => p.Name).First()).IsEqual("screw.M3.01");

        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(2);
        var screws = Screws(runner);
        AssertThat(screws.Count).IsEqual(5);
        var body = BenchOf(runner).CaseBody;
        foreach (var (name, local) in points)
        {
            // the screw whose point carries this name sits where the model says (in the case's own frame)
            var screw = screws.Single(s => s.GetParent().Name == ModelNames.ToGodotName(name));
            var found = body.ToLocal(screw.GlobalPosition);
            AssertThat(found.DistanceTo(local)).IsLess(0.0005f);
        }
    }

    [TestCase]
    public async Task A_moved_point_in_a_fixture_model_moves_its_screw()
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var main = GD.Load<PackedScene>(MainScene).Instantiate<Bench>();
        var point = (Node3D)main.FindChild(ModelNames.ToGodotName("screw.M3.03"), true, false);
        var moved = point.Position + new Vector3(0.03f, -0.02f, 0);
        point.Position = moved;
        root.AddChild(main);
        try
        {
            await root.GetTree().ToSignal(root.GetTree(), SceneTree.SignalName.ProcessFrame);
            var screw = main.CaseBody.FindChildren("Screw", "Node3D", true, false).Cast<Node3D>()
                .Single(s => s.GetParent() == point);
            AssertThat(main.CaseBody.ToLocal(screw.GlobalPosition).DistanceTo(moved)).IsLess(0.0005f);
            // and the other four are where they were
            AssertThat(main.CaseBody.FindChildren("Screw", "Node3D", true, false).Count).IsEqual(5);
        }
        finally
        {
            root.RemoveChild(main);
            main.Free();
        }
    }
}
