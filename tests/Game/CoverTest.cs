using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core;
using PcShop.Game;
using static GdUnit4.Assertions;
using static PcShop.Tests.BenchHelpers;

namespace PcShop.Tests;

/// <summary>R13 to R15, R19 (AC17, AC18, AC19, AC23): the cover is locked while a screw is in (shake and click), slides off and is set aside once the screws are out, and goes back on with the screws put back from the tray.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CoverTest
{
    private static readonly Vector3 Outward = new(0, 0, -1);

    private static CoverView CoverOf(ISceneRunner runner) => BenchOf(runner).CoverControl;

    // Every screw out and in the tray, as holding each for a full second does (ScrewsTest holds them for real).
    private static async Task TakeScrewsOut(ISceneRunner runner)
    {
        foreach (var screw in Screws(runner))
        {
            var view = ScrewView.Of(screw)!;
            view.State.Hold(10);
            view.Apply();
        }

        // each screw falls into the tray, and the count goes up as it lands
        await runner.AwaitMillis(600);
    }

    // The pointer's step, in frame pixels, for a slide of one metre along the rails at the cover's place now (as the eye sees them).
    private static (Vector2 Direction, double PixelsPerMetre) RailsOnScreen(ISceneRunner runner)
    {
        var body = BenchOf(runner).CaseBody;
        var camera = CameraOf(runner);
        var origin = body.ToGlobal(Outward * (float)CoverOf(runner).State.Position);
        var rails = body.GlobalBasis * Outward;
        var a = camera.UnprojectPosition(origin);
        var b = camera.UnprojectPosition(origin + (rails * 0.1f));
        return ((b - a).Normalized(), System.Math.Max((b - a).Length() / 0.1, 60));
    }

    // Presses on the cover, moves the pointer as far as it takes to slide the cover by <metres> (back is positive), and lets go.
    private static async Task DragCover(ISceneRunner runner, Vector2 pressAt, double metres)
    {
        runner.SimulateMouseMove(pressAt);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        var steps = (int)System.Math.Ceiling(System.Math.Abs(metres) / 0.03);
        var at = pressAt;
        for (var i = 0; i < steps; i++)
        {
            var (direction, pixelsPerMetre) = RailsOnScreen(runner);
            at += direction * (float)(pixelsPerMetre * metres / steps);
            runner.SimulateMouseMove(at);
            await runner.AwaitInputProcessed();
        }

        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    // Turns the case until the cover shows its length across the frame (the rails go sideways on screen), then returns a point on the cover.
    private static async Task<Vector2> ShowCover(ISceneRunner runner)
    {
        await runner.SimulateFrames(3);
        var cover = CoverOf(runner).Cover;
        await TurnBy(runner, 90);
        var at = await ShowScrew(runner, cover);
        AssertThat(at is not null).IsTrue();
        return at!.Value;
    }

    // Waits for the cover's trip (the eye easing out, the cover travelling, the eye easing back) to end; returns the eye's distance when the cover began to travel.
    private static async Task<double> AwaitTrip(ISceneRunner runner)
    {
        var cover = CoverOf(runner);
        var view = CameraOf(runner).View!;
        var atTravel = double.NaN;
        await Wait.Until(
            runner,
            () =>
            {
                if (cover.Trip.Leg == CoverLeg.Travelling && double.IsNaN(atTravel))
                {
                    atTravel = view.Distance;
                }

                return !cover.Trip.Running;
            },
            CoverTripTimeout,
            "the cover's trip to end");
        await runner.SimulateFrames(2);
        return atTravel;
    }

    // With every screw out: pulls the cover off its rails and waits until it has gone to the background.
    private static async Task TakeCoverToBackground(ISceneRunner runner, Vector2 at)
    {
        await TakeScrewsOut(runner);
        await DragCover(runner, at, 1.0);
        AssertThat(CoverOf(runner).State.IsAside).IsTrue();
        await AwaitTrip(runner);
        AssertThat(CoverOf(runner).Trip.CanFetch).IsTrue();
    }

    // Clicks the cover where it rests in the background (the pointer is put on the cover, as a player does) and waits for it to come back.
    private static async Task<double> FetchCover(ISceneRunner runner)
    {
        var cover = CoverOf(runner);
        var at = PointOn(runner, cover.Cover);
        AssertThat(at is not null).IsTrue();
        await Drag(runner, MouseButton.Left, at!.Value, at.Value);
        AssertThat(cover.Trip.Running).IsTrue();
        return await AwaitTrip(runner);
    }

    private static Transform3D BackgroundPoint(ISceneRunner runner) =>
        ((Node3D)BenchOf(runner).FindChild(ModelNames.ToGodotName("place.cover_background"), true, false)).GlobalTransform;

    private static Aabb CaseOnlyBox(ISceneRunner runner)
    {
        var body = BenchOf(runner).CaseBody;
        var meshes = body.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()
            .Where(m => !CoverOf(runner).Cover.IsAncestorOf(m) && !m.GetParent().IsInGroup(Bench.ScrewGroup) && !m.IsInGroup(ScrewView.HoleGroup)
                && Screws(runner).All(s => !s.IsAncestorOf(m)))
            .ToList();
        var box = OwnBox(meshes[0]);
        foreach (var mesh in meshes.Skip(1))
        {
            box = box.Merge(OwnBox(mesh));
        }

        return box;
    }

    [TestCase]
    public async Task While_a_screw_is_in_a_drag_on_the_cover_shakes_it_and_clicks_but_does_not_move_it()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var home = cover.Cover.Position;
        var yaw = CameraOf(runner).View!.Yaw;
        AssertThat(cover.ShakeCount).IsEqual(0);

        // the first move of a drag along the rails starts the shake and the click
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(at + (RailsOnScreen(runner).Direction * 20));
        await runner.AwaitInputProcessed();
        AssertThat(cover.IsShaking).IsTrue();
        AssertThat(cover.Click.Playing).IsTrue();
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.AwaitMillis(450);
        AssertThat(cover.IsShaking).IsFalse();

        // and the whole drag, back and further back
        await DragCover(runner, at, 0.3);

        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(cover.ShakeCount).IsGreater(0);
        AssertThat(cover.IsShaking).IsTrue();
        AssertThat(cover.ClickCount).IsEqual(cover.ShakeCount);
        AssertThat(cover.ShakeCount).IsEqual(2);
        AssertThat(cover.Click.Stream is not null).IsTrue();
        // shaking is a movement of the cover's own, so the net position along the rails is what it was
        AssertThat(cover.Cover.Position.Z).IsEqualApprox(home.Z, 0.0001f);
        // and a press on the cover does not turn the view
        AssertThat(CameraOf(runner).View!.Yaw).IsEqual(yaw);

        await runner.AwaitMillis(450);
        AssertThat(cover.IsShaking).IsFalse();
        AssertThat(cover.Cover.Position).IsEqual(home);
    }

    [TestCase]
    public async Task A_drag_on_the_cover_with_one_screw_still_in_is_just_as_locked()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var screws = Screws(runner);
        foreach (var screw in screws.Skip(1))
        {
            ScrewView.Of(screw)!.State.Hold(10);
        }

        // the last one is half undone: still in
        ScrewView.Of(screws[0])!.State.Hold(0.5);
        await DragCover(runner, at, 0.3);
        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.ShakeCount).IsEqual(1);
    }

    [TestCase]
    public async Task With_every_screw_out_the_cover_follows_the_drag_and_past_the_end_of_the_rails_goes_to_the_background_clear_of_the_case()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeScrewsOut(runner);
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(5);

        await DragCover(runner, at, 0.2);
        AssertThat(cover.State.Position).IsEqualApprox(0.2, 0.01);
        AssertThat(cover.State.IsAside).IsFalse();
        AssertThat(cover.Trip.Running).IsFalse();
        AssertThat(cover.Cover.Position.Z).IsEqualApprox(-(float)cover.State.Position, 0.0005f);
        AssertThat(cover.ShakeCount).IsEqual(0);
        // still overlapping the case at this point: it is on its rails
        await runner.SimulateFrames(2);
        AssertThat(MeshBox(cover.Cover).Intersects(CaseOnlyBox(runner))).IsTrue();

        // the press moves with the cover: take it again where it is, and pull on past the end of the rails
        var again = await ShowScrew(runner, cover.Cover);
        AssertThat(again is not null).IsTrue();
        await DragCover(runner, again!.Value, 0.6);
        AssertThat(cover.State.IsAside).IsTrue();
        AssertThat(cover.Trip.Running).IsTrue();
        await AwaitTrip(runner);

        // it is where the bench's place.cover_background point says, off the turntable, and no longer overlaps the case
        var bench = BenchOf(runner);
        var point = BackgroundPoint(runner);
        var origin = (Node3D)bench.FindChild(ModelNames.ToGodotName("case_origin"), true, false);
        AssertThat(cover.Cover.GetParent()).IsEqual(bench.Stage);
        AssertThat(cover.Cover.GlobalPosition.DistanceTo(point.Origin)).IsLess(0.001f);
        AssertThat(MeshBox(cover.Cover).Intersects(CaseOnlyBox(runner))).IsFalse();
        // it stands on the bench's top, at the bench's height, leaning against the wall at the back and not through it
        var box = MeshBox(cover.Cover);
        AssertThat(box.Position.Y).IsEqualApprox(origin.GlobalPosition.Y, 0.001f);
        var wall = (Node3D)bench.FindChild("backdrop", true, false)!;
        AssertThat(box.Position.Z).IsGreaterEqual(MeshBox(wall).End.Z - 0.001f);
        AssertThat(box.Size.Y).IsGreater(0.2f);

        // behind the case as the eye sees it: further from the camera than the case
        var camera = CameraOf(runner);
        AssertThat(box.GetCenter().DistanceTo(camera.GlobalPosition)).IsGreater(MeshBox(bench.CaseBody).GetCenter().DistanceTo(camera.GlobalPosition));

        // and the whole of it can be seen at the whole-bench zoom, at the player's own yaw
        await ZoomOutFully(runner);
        var seen = MeshBox(cover.Cover);
        for (var i = 0; i < 8; i++)
        {
            var corner = camera.UnprojectPosition(seen.GetEndpoint(i));
            AssertThat(camera.IsPositionBehind(seen.GetEndpoint(i))).IsFalse();
            AssertThat(corner.X).IsBetween(0f, 640f);
            AssertThat(corner.Y).IsBetween(0f, 480f);
        }
    }

    [TestCase]
    public async Task The_cover_stays_clear_of_the_backdrop_wall_at_its_slide_off_place_and_all_along_its_trip_at_any_yaw()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var bench = BenchOf(runner);
        var view = CoverOf(runner);
        var wall = (Node3D)bench.FindChild("backdrop", true, false)!;
        // the wall's front face, the side towards the case (the glTF's +y is -z here)
        var front = MeshBox(wall).End.Z;

        // the cover's corners in its own frame, as it sits now
        var toLocal = view.Cover.GlobalTransform.AffineInverse();
        var corners = new List<Vector3>();
        foreach (var mesh in view.Cover.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
        {
            var box = mesh.GlobalTransform * mesh.GetAabb();
            for (var i = 0; i < 8; i++)
            {
                corners.Add(toLocal * box.GetEndpoint(i));
            }
        }

        var slideOff = float.MaxValue;
        var trip = float.MaxValue;
        for (var degrees = 0; degrees < 360; degrees += 15)
        {
            bench.Turntable.Rotation = new Vector3(0, Mathf.DegToRad(degrees), 0);
            for (var step = 0; step <= 20; step++)
            {
                var pose = view.TripPose(toBackground: true, step / 20f);
                var nearest = corners.Min(c => (pose * c).Z) - front;
                trip = Mathf.Min(trip, nearest);
                if (step == 0)
                {
                    slideOff = Mathf.Min(slideOff, nearest);
                }
            }
        }

        GD.Print($"cover to wall: slide-off place {slideOff:F3} m, whole trip {trip:F3} m");
        // clear of the wall with a margin where it starts, and never through it on the way (it ends 1 cm short, leaning on it)
        AssertThat(slideOff).IsGreater(0.1f);
        AssertThat(trip).IsGreater(0f);
    }

    [TestCase]
    public async Task Going_to_the_background_eases_the_eye_out_then_moves_the_cover_then_eases_the_eye_back_to_where_it_was()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var camera = CameraOf(runner);
        await TakeScrewsOut(runner);
        var before = camera.View!.Distance;
        AssertThat(before).IsLess(camera.View.Limits.ZoomOut);

        await DragCover(runner, at, 1.0);
        AssertThat(cover.State.IsAside).IsTrue();
        AssertThat(cover.Trip.Running).IsTrue();
        AssertThat(cover.Trip.ToBackground).IsTrue();
        // the cover is still on the turntable while the eye eases out
        AssertThat(cover.Cover.GetParent()).IsEqual(BenchOf(runner).CaseBody);
        var atTravel = await AwaitTrip(runner);

        // the eye was all the way out when the cover set off, and is back where the player had it
        AssertThat(atTravel).IsEqual(camera.View.Limits.ZoomOut);
        AssertThat(camera.View.Distance).IsEqualApprox(before, 0.0001);
        AssertThat(camera.View.IsEasing).IsFalse();
        AssertThat(cover.Cover.GetParent()).IsEqual(BenchOf(runner).Stage);
        AssertThat(cover.Cover.GlobalTransform.Origin.DistanceTo(BackgroundPoint(runner).Origin)).IsLess(0.001f);
    }

    [TestCase]
    public async Task Zooming_during_the_trip_ends_the_eyes_ease_and_the_trip_still_finishes()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var camera = CameraOf(runner);
        await TakeScrewsOut(runner);
        await DragCover(runner, at, 1.0);
        AssertThat(cover.Trip.Running).IsTrue();

        runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        await runner.AwaitInputProcessed();
        var zoomed = camera.View!.Distance;
        await AwaitTrip(runner);

        // the player's zoom stands: the eye is not pulled back to where it was
        AssertThat(camera.View.Distance).IsEqualApprox(zoomed, 0.0001);
        AssertThat(cover.Cover.GetParent()).IsEqual(BenchOf(runner).Stage);
    }

    [TestCase]
    public async Task Turning_the_case_leaves_the_cover_in_the_background_where_it_is()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var bench = BenchOf(runner);
        await TakeCoverToBackground(runner, at);
        var benchModel = (Node3D)runner.FindChild("BenchModel");
        var lid = cover.Cover.GlobalTransform;
        var benchBefore = benchModel.GlobalTransform;
        var caseBefore = bench.CaseBody.GlobalTransform;
        var cameraBefore = CameraOf(runner).GlobalPosition;

        await TurnBy(runner, 70);
        await TurnBy(runner, 50);

        AssertThat(bench.CaseBody.GlobalTransform).IsNotEqual(caseBefore);
        AssertThat(cover.Cover.GlobalTransform).IsEqual(lid);
        AssertThat(benchModel.GlobalTransform).IsEqual(benchBefore);
        AssertThat(CameraOf(runner).GlobalPosition.DistanceTo(cameraBefore)).IsLess(0.0001f);
    }

    [TestCase]
    public async Task The_cover_in_the_background_can_be_seen_and_is_named_when_hovered()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeCoverToBackground(runner, at);

        // at the start zoom the lid may be out of the frame: zoom out as a player does, then it can be found and named
        await ZoomOutFully(runner);
        var found = PointOn(runner, cover.Cover);
        AssertThat(found is not null).IsTrue();
        PickerOf(runner).PickAt(found!.Value, out var label);
        AssertThat(label).IsEqual("Cover");
        runner.SimulateMouseMove(found.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(3);
        AssertThat(HudOf(runner).LabelVisible).IsTrue();
        AssertThat(HudOf(runner).LabelText.Text).IsEqual("Cover");
    }

    [TestCase]
    public async Task Clicking_the_cover_in_the_background_brings_it_back_beside_the_case_lined_up_with_the_case_as_it_is_turned_now()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var camera = CameraOf(runner);
        var body = BenchOf(runner).CaseBody;
        await TakeCoverToBackground(runner, at);
        await ZoomOutFully(runner);
        await TurnBy(runner, 40);
        var before = camera.View!.Distance;
        var zoomedOut = before == camera.View.Limits.ZoomOut;
        AssertThat(zoomedOut).IsTrue();
        // come back in a little so there is a distance to return to
        runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        await runner.AwaitInputProcessed();
        before = camera.View.Distance;
        AssertThat(before).IsLess(camera.View.Limits.ZoomOut);

        var atTravel = await FetchCover(runner);

        AssertThat(atTravel).IsEqual(camera.View.Limits.ZoomOut);
        AssertThat(camera.View.Distance).IsEqualApprox(before, 0.0001);
        AssertThat(cover.Trip.Detached).IsFalse();
        AssertThat(cover.State.IsAside).IsTrue();
        AssertThat(cover.Cover.GetParent()).IsEqual(body);
        // at its slide-off place on the rails' line, turned with the case as it is now
        var slide = body.ToGlobal(Outward * (float)cover.State.Travel);
        AssertThat(cover.Cover.GlobalPosition.DistanceTo(slide)).IsLess(0.001f);
        AssertThat((cover.Cover.GlobalBasis.X - body.GlobalBasis.X).Length()).IsLess(0.001f);
        AssertThat((cover.Cover.GlobalBasis.Y - body.GlobalBasis.Y).Length()).IsLess(0.001f);
        AssertThat(cover.State.Position).IsEqual(cover.State.Travel);
    }

    [TestCase]
    public async Task Clicking_the_cover_in_the_background_works_with_the_screwdriver_chosen_too()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeCoverToBackground(runner, at);
        await ChooseScrewdriver(runner);
        await ZoomOutFully(runner);

        await FetchCover(runner);

        AssertThat(cover.Trip.Detached).IsFalse();
        AssertThat(cover.Cover.GetParent()).IsEqual(BenchOf(runner).CaseBody);
    }

    [TestCase]
    public async Task A_click_on_empty_bench_leaves_the_cover_in_the_background()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeCoverToBackground(runner, at);

        await Drag(runner, MouseButton.Left, new Vector2(4, 475), new Vector2(4, 475));
        await runner.AwaitMillis(200);

        AssertThat(cover.Trip.Running).IsFalse();
        AssertThat(cover.Trip.CanFetch).IsTrue();
    }

    [TestCase]
    public async Task The_cover_travel_is_the_models_data()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        var cover = CoverOf(runner);
        var node = new[] { cover.Cover }.Concat(cover.Cover.FindChildren("*", "Node3D", true, false).Cast<Node3D>())
            .First(n => ModelData.ParseCoverTravel(ModelExtras.Of(n)).IsValid);
        AssertThat(cover.State.Travel).IsEqual(ModelData.ParseCoverTravel(ModelExtras.Of(node)).Value);
    }

    [TestCase]
    public async Task Putting_the_cover_back_then_holding_on_each_empty_hole_puts_the_screws_back_and_closes_the_case()
    {
        var runner = ISceneRunner.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeCoverToBackground(runner, at);
        var tray = HudOf(runner).Tray;
        AssertThat(tray.Tray.Count).IsEqual(5);
        var holes = runner.Scene().GetTree().GetNodesInGroup(ScrewView.HoleGroup).Cast<Node3D>().ToList();
        AssertThat(holes.Count).IsEqual(5);
        // with the cover off there is nothing to screw into
        AssertThat(holes.Any(h => h.Visible)).IsFalse();

        // click it in the background to bring it back beside the case, then drag it back on: take hold of it where it lies, and pull it towards the case
        await ZoomOutFully(runner);
        await FetchCover(runner);
        var aside = await ShowScrew(runner, cover.Cover);
        AssertThat(aside is not null).IsTrue();
        await DragCover(runner, aside!.Value, -1.0);
        await runner.SimulateFrames(2);
        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(cover.State.IsAside).IsFalse();
        AssertThat(cover.Cover.Position.Length()).IsLess(0.0005f);
        AssertThat(holes.All(h => h.Visible)).IsTrue();
        AssertThat(tray.Tray.Count).IsEqual(5);

        await ChooseScrewdriver(runner);
        for (var n = 5; n > 0; n--)
        {
            var hole = holes.First(h => ScrewView.OfHole(h)!.State.IsOut);
            var found = await ShowScrew(runner, hole);
            AssertThat(found is not null).IsTrue();
            runner.SimulateMouseMove(found!.Value);
            await runner.AwaitInputProcessed();
            await runner.SimulateFrames(2);
            runner.SimulateMouseButtonPress(MouseButton.Left);
            await runner.AwaitInputProcessed();
            await runner.AwaitMillis(400);
            // still out of the case, the tray not yet down, the screw winding in
            AssertThat(ScrewView.OfHole(hole)!.State.IsRefitting).IsTrue();
            AssertThat(tray.Tray.Count).IsEqual(n);
            await runner.AwaitMillis(900);
            runner.SimulateMouseButtonRelease(MouseButton.Left);
            await runner.AwaitInputProcessed();
            AssertThat(tray.Tray.Count).IsEqual(n - 1);
            AssertThat(ScrewView.OfHole(hole)!.State.IsOut).IsFalse();
            AssertThat(ScrewView.OfHole(hole)!.Screw.Visible).IsTrue();
            AssertThat(hole.Visible).IsFalse();
        }

        // the case is closed again: no screw out, tray at 0, cover locked
        AssertThat(tray.Tray.Count).IsEqual(0);
        AssertThat(tray.Text.Text).IsEqual("Tray: 0");
        AssertThat(Screws(runner).All(s => ScrewView.Of(s)!.State.Progress == 0.0)).IsTrue();
        AssertThat(cover.State.IsClosed).IsTrue();
        var shakes = cover.ShakeCount;
        var again = await ShowScrew(runner, cover.Cover);
        await DragCover(runner, again!.Value, 0.3);
        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.ShakeCount).IsGreater(shakes);
    }

    [TestCase]
    public async Task Letting_go_of_a_put_back_early_leaves_the_hole_empty_and_the_tray_as_it_was()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        await TakeScrewsOut(runner);
        await runner.SimulateFrames(2);
        await ChooseScrewdriver(runner);
        var hole = runner.Scene().GetTree().GetNodesInGroup(ScrewView.HoleGroup).Cast<Node3D>().First();
        var found = await ShowScrew(runner, hole);
        AssertThat(found is not null).IsTrue();
        runner.SimulateMouseMove(found!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.AwaitMillis(400);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);

        var view = ScrewView.OfHole(hole)!;
        AssertThat(view.State.IsOut).IsTrue();
        AssertThat(view.State.IsRefitting).IsFalse();
        AssertThat(view.Screw.Visible).IsFalse();
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(5);
    }

    [TestCase]
    public async Task Holding_on_an_empty_hole_with_an_empty_tray_does_nothing()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        await TakeScrewsOut(runner);
        await runner.SimulateFrames(2);
        var tray = HudOf(runner).Tray.Tray;
        while (tray.TryTake())
        {
        }

        AssertThat(tray.Count).IsEqual(0);
        await ChooseScrewdriver(runner);
        var hole = runner.Scene().GetTree().GetNodesInGroup(ScrewView.HoleGroup).Cast<Node3D>().First();
        var found = await ShowScrew(runner, hole);
        AssertThat(found is not null).IsTrue();
        runner.SimulateMouseMove(found!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.AwaitMillis(1300);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();

        var view = ScrewView.OfHole(hole)!;
        AssertThat(view.State.IsOut).IsTrue();
        AssertThat(view.State.IsRefitting).IsFalse();
        AssertThat(tray.Count).IsEqual(0);
        AssertThat(HudOf(runner).Tray.Text.Text).IsEqual("Tray: 0");
    }

    [TestCase]
    public async Task With_no_tool_chosen_holding_on_an_empty_hole_does_nothing()
    {
        var runner = ISceneRunner.Load(MainScene);
        await runner.SimulateFrames(3);
        await TakeScrewsOut(runner);
        await runner.SimulateFrames(2);
        var hole = runner.Scene().GetTree().GetNodesInGroup(ScrewView.HoleGroup).Cast<Node3D>().First();
        var found = await ShowScrew(runner, hole);
        AssertThat(found is not null).IsTrue();
        runner.SimulateMouseMove(found!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(2);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.AwaitMillis(1300);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(5);
        AssertThat(ScrewView.OfHole(hole)!.State.IsOut).IsTrue();
    }

    [TestCase]
    public void The_click_is_a_short_sound_with_its_provenance_recorded()
    {
        var stream = GD.Load<AudioStream>(CoverView.ClickPath);
        AssertThat(stream is not null).IsTrue();
        AssertThat(stream!.GetLength()).IsLess(1.0);
        AssertThat(stream.GetLength()).IsGreater(0.0);

        var readme = File.ReadAllText(ProjectSettings.GlobalizePath("res://assets/sounds/README.md"));
        AssertThat(readme.Contains("click.wav")).IsTrue();
        AssertThat(readme.Contains("make_click.py")).IsTrue();
        AssertThat(readme.Contains("not from an existing game")).IsTrue();
        AssertThat(readme.Contains("Made for this project")).IsTrue();
        AssertThat(File.Exists(ProjectSettings.GlobalizePath("res://tools/make_click.py"))).IsTrue();
    }
}
