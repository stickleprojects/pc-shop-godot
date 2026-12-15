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
using static PcShop.Tests.BenchPoints;
using static PcShop.Tests.CoverHelpers;

namespace PcShop.Tests;

/// <summary>R13 to R15, R19 (AC17, AC18, AC19, AC23): the cover is locked while a screw is in (shake and click), slides off and is set aside once the screws are out, and goes back on with the screws put back from the tray.</summary>
[TestSuite]
[RequireGodotRuntime]
public class CoverTest
{
    // Chosen, not derived: how far the pointer moves in the first move of a drag on a locked cover, in pixels, enough to start the shake.
    private const float FirstMovePixels = 20;

    // Chosen, not derived: a slide, in metres, that a free cover would follow, tried on a locked one.
    private const double LockedDragMetres = 0.3;

    // Chosen, not derived: a slide that stops short of the end of the rails (the cover is not aside), in metres.
    private const double ShortSlideMetres = 0.2;

    // The cover follows the pointer to within this, in metres: the pointer moves in whole pixels.
    private const double FollowTolerance = 0.01;

    // Chosen, not derived: turns before the cover is taken off, and before and after it is fetched.
    private const float TurnAwayDegrees = 70;
    private const float TurnOnDegrees = 50;
    private const float TurnBeforeFetchDegrees = 40;

    // The longest the click may be, in seconds: it is a short sound, not a clip.
    private const double ClickMaxSeconds = 1.0;

    // A box has eight corners.
    private const int BoxCorners = 8;

    // Chosen, not derived: the lowest the standing cover may be, in metres, to count as upright against the wall.
    private const float StandingHeightMetres = 0.2f;

    // Chosen, not derived: how far the cover's corners must be from the wall's front where it starts, in metres.
    private const float WallClearanceMetres = 0.1f;

    // Chosen, not derived: how far the turntable turns between the yaws the wall test tries, and how many samples it takes along the trip.
    private const int YawStepDegrees = 15;
    private const int TripSamples = 20;

    // Turns the case until the cover shows its length across the frame (the rails go sideways on screen), then returns a point on the cover.
    // Chosen, not derived: a drag that goes half the way a pull needs to set the cover aside.
    private const double HalfWay = 0.5;

    // Chosen, not derived: a drag long enough to turn the view if it were not the cover's.
    private const float PanPixels = 80;

    private static async Task<Vector2> ShowCover(ISceneRunner runner)
    {
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var cover = CoverOf(runner).Cover;
        await TurnBy(runner, SideTurnDegrees);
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
        await runner.SimulateFrames(TestFrames.SettleFrames);
        return atTravel;
    }

    // With every screw out: pulls the cover off its rails and waits until it has gone to the background.
    private static async Task TakeCoverToBackground(ISceneRunner runner, Vector2 at)
    {
        await TakeScrewsOut(runner);
        await DragCover(runner, at, PastTheEnd(CoverOf(runner)));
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
        Nodes.Find<Node3D>(BenchOf(runner), ModelNames.ToGodotName("place.cover_background")).GlobalTransform;

    private static Aabb CaseOnlyBox(ISceneRunner runner)
    {
        var body = BenchOf(runner).CaseBody;
        var meshes = Nodes.FindAll<MeshInstance3D>(body, "*")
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

    // Waits for the cover's shake to end.
    private static Task ShakeEnd(CoverView cover, ISceneRunner runner) =>
        Wait.Until(runner, () => !cover.IsShaking, TestTimings.Beyond(CoverShake.Seconds), "the cover's shake to end");

    [TestCase]
    public async Task While_a_screw_is_in_a_drag_on_the_cover_shakes_it_and_clicks_but_does_not_move_it()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var home = cover.Cover.Position;
        var yaw = CameraOf(runner).View!.Yaw;
        AssertThat(cover.ShakeCount).IsEqual(0);

        // the first move of a drag along the rails starts the shake and the click
        runner.SimulateMouseMove(at);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        runner.SimulateMouseMove(at + (RailsOnScreen(runner).Direction * FirstMovePixels));
        await runner.AwaitInputProcessed();
        AssertThat(cover.IsShaking).IsTrue();
        AssertThat(BenchOf(runner).Sound.Player.Playing).IsTrue();
        AssertThat(HudOf(runner).Captions.Text.Text).IsEqual(BenchOf(runner).Shop.Data.CueFor(SoundIds.Click).Caption);
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await ShakeEnd(cover, runner);
        var shakesAfterFirstMove = cover.ShakeCount;
        AssertThat(shakesAfterFirstMove).IsEqual(1);

        // and the whole drag, back and further back
        await DragCover(runner, at, LockedDragMetres);

        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(cover.ShakeCount).IsGreater(0);
        AssertThat(cover.IsShaking).IsTrue();
        AssertThat(cover.ClickCount).IsEqual(cover.ShakeCount);
        AssertThat(BenchOf(runner).Sound.Log.Entries.Count(entry => entry.Cue.Id == SoundIds.Click)).IsEqual(cover.ClickCount);
        AssertThat(cover.ShakeCount).IsEqual(shakesAfterFirstMove + 1);
        AssertThat(BenchOf(runner).Sound.LastStream is not null).IsTrue();
        // shaking is a movement of the cover's own, so the net position along the rails is what it was
        AssertThat(cover.Cover.Position.Z).IsEqualApprox(home.Z, Tolerances.Unmoved);
        // and a press on the cover does not turn the view
        AssertThat(CameraOf(runner).View!.Yaw).IsEqual(yaw);

        await ShakeEnd(cover, runner);
        AssertThat(cover.Cover.Position).IsEqual(home);
    }

    [TestCase]
    public async Task A_drag_on_the_cover_with_one_screw_still_in_is_just_as_locked()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var screws = Screws(runner);
        foreach (var screw in screws.Skip(1))
        {
            Nodes.ScrewViewOf(screw).State.Hold(ScrewState.MaxHoldSeconds);
        }

        // the last one is half undone: still in
        Nodes.ScrewViewOf(screws[0]).State.Hold(Bench.HoldSeconds() * PartialHoldShare);
        await DragCover(runner, at, LockedDragMetres);
        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.ShakeCount).IsEqual(1);
    }

    [TestCase]
    public async Task With_every_screw_out_the_cover_follows_the_drag_and_past_the_end_of_the_rails_goes_to_the_background_clear_of_the_case()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeScrewsOut(runner);
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(Screws(runner).Count);

        await DragCover(runner, at, ShortSlideMetres);
        AssertThat(cover.State.Position).IsEqualApprox(ShortSlideMetres, FollowTolerance);
        AssertThat(cover.State.IsAside).IsFalse();
        AssertThat(cover.Trip.Running).IsFalse();
        AssertThat(cover.Cover.Position.Z).IsEqualApprox(-(float)cover.State.Position, Tolerances.Computed);
        AssertThat(cover.ShakeCount).IsEqual(0);
        // still overlapping the case at this point: it is on its rails
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(MeshBox(cover.Cover).Intersects(CaseOnlyBox(runner))).IsTrue();

        // the press moves with the cover: take it again where it is, and pull on past the end of the rails
        var again = await ShowScrew(runner, cover.Cover);
        AssertThat(again is not null).IsTrue();
        await DragCover(runner, again!.Value, PastTheEnd(cover) - cover.State.Position);
        AssertThat(cover.State.IsAside).IsTrue();
        AssertThat(cover.Trip.Running).IsTrue();
        await AwaitTrip(runner);

        // it is where the bench's place.cover_background point says, off the turntable, and no longer overlaps the case
        var bench = BenchOf(runner);
        var point = BackgroundPoint(runner);
        var origin = Nodes.Find<Node3D>(bench, ModelNames.ToGodotName("case_origin"));
        AssertThat(cover.Cover.GetParent()).IsEqual(bench.Stage);
        AssertThat(cover.Cover.GlobalPosition.DistanceTo(point.Origin)).IsLess(Tolerances.Placed);
        AssertThat(MeshBox(cover.Cover).Intersects(CaseOnlyBox(runner))).IsFalse();
        // it stands on the bench's top, at the bench's height, leaning against the wall at the back and not through it
        var box = MeshBox(cover.Cover);
        AssertThat(box.Position.Y).IsEqualApprox(origin.GlobalPosition.Y, Tolerances.Placed);
        var wall = Nodes.Find<Node3D>(bench, "backdrop");
        AssertThat(box.Position.Z).IsGreaterEqual(MeshBox(wall).End.Z - Tolerances.Placed);
        AssertThat(box.Size.Y).IsGreater(StandingHeightMetres);

        // behind the case as the eye sees it: further from the camera than the case
        var camera = CameraOf(runner);
        AssertThat(box.GetCenter().DistanceTo(camera.GlobalPosition)).IsGreater(MeshBox(bench.CaseBody).GetCenter().DistanceTo(camera.GlobalPosition));

        // and the whole of it can be seen at the whole-bench zoom, at the player's own yaw
        await ZoomOutFully(runner);
        var seen = MeshBox(cover.Cover);
        for (var i = 0; i < BoxCorners; i++)
        {
            var corner = camera.UnprojectPosition(seen.GetEndpoint(i));
            AssertThat(camera.IsPositionBehind(seen.GetEndpoint(i))).IsFalse();
            AssertThat(corner.X).IsBetween(0f, TestFrames.Width);
            AssertThat(corner.Y).IsBetween(0f, TestFrames.Height);
        }
    }

    [TestCase]
    public async Task The_cover_stays_clear_of_the_backdrop_wall_at_its_slide_off_place_and_all_along_its_trip_at_any_yaw()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var bench = BenchOf(runner);
        var view = CoverOf(runner);
        var wall = Nodes.Find<Node3D>(bench, "backdrop");
        // the wall's front face, the side towards the case (the glTF's +y is -z here)
        var front = MeshBox(wall).End.Z;

        // the cover's corners in its own frame, as it sits now
        var toLocal = view.Cover.GlobalTransform.AffineInverse();
        var corners = new List<Vector3>();
        foreach (var mesh in Nodes.FindAll<MeshInstance3D>(view.Cover, "*"))
        {
            var box = mesh.GlobalTransform * mesh.GetAabb();
            for (var i = 0; i < BoxCorners; i++)
            {
                corners.Add(toLocal * box.GetEndpoint(i));
            }
        }

        var slideOff = float.MaxValue;
        var trip = float.MaxValue;
        for (var degrees = 0; degrees < CircleDegrees; degrees += YawStepDegrees)
        {
            bench.Turntable.Rotation = new Vector3(0, Mathf.DegToRad(degrees), 0);
            for (var step = 0; step <= TripSamples; step++)
            {
                var pose = view.TripPose(toBackground: true, step / (float)TripSamples);
                var nearest = corners.Min(c => (pose * c).Z) - front;
                trip = Mathf.Min(trip, nearest);
                if (step == 0)
                {
                    slideOff = Mathf.Min(slideOff, nearest);
                }
            }
        }

        GD.Print($"cover to wall: slide-off place {slideOff:F3} m, whole trip {trip:F3} m");
        // clear of the wall with a margin where it starts, and never through it on the way (it ends short of it, leaning on it)
        AssertThat(slideOff).IsGreater(WallClearanceMetres);
        AssertThat(trip).IsGreater(0f);
    }

    [TestCase]
    public async Task Going_to_the_background_eases_the_eye_out_then_moves_the_cover_then_eases_the_eye_back_to_where_it_was()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var camera = CameraOf(runner);
        await TakeScrewsOut(runner);
        var before = camera.View!.Distance;
        AssertThat(before).IsLess(camera.View.Limits.ZoomOut);

        // The trip runs on real time while the drag takes frames, so on a loaded machine a leg can end before the
        // drag does: what each leg looked like is recorded as the leg starts, not read after the drag.
        var legs = new List<CoverLeg>();
        Node? parentWhenEasingOut = null;
        var atTravel = double.NaN;
        cover.Trip.LegChanged += leg =>
        {
            legs.Add(leg);
            if (leg == CoverLeg.EasingOut)
            {
                parentWhenEasingOut = cover.Cover.GetParent();
            }
            else if (leg == CoverLeg.Travelling)
            {
                atTravel = camera.View!.Distance;
            }
        };

        await DragCover(runner, at, PastTheEnd(cover));
        AssertThat(cover.State.IsAside).IsTrue();
        AssertThat(legs.Count).IsGreater(0);
        AssertThat(legs[0]).IsEqual(CoverLeg.EasingOut);
        AssertThat(cover.Trip.ToBackground).IsTrue();
        // the cover is still on the turntable while the eye eases out
        AssertThat(parentWhenEasingOut).IsEqual(BenchOf(runner).CaseBody);
        await Wait.Until(runner, () => !cover.Trip.Running, CoverTripTimeout, "the cover's trip to end");
        // out, then the cover, then back: each leg starts after the one before it
        AssertThat(legs.IndexOf(CoverLeg.EasingOut)).IsEqual(0);
        AssertThat(legs.IndexOf(CoverLeg.Travelling)).IsGreater(legs.IndexOf(CoverLeg.EasingOut));
        AssertThat(legs.IndexOf(CoverLeg.EasingIn)).IsGreater(legs.IndexOf(CoverLeg.Travelling));

        // the eye was all the way out when the cover set off, and is back where the player had it
        AssertThat(atTravel).IsEqual(camera.View.Limits.ZoomOut);
        AssertThat(camera.View.Distance).IsEqualApprox(before, Tolerances.Unmoved);
        AssertThat(camera.View.IsEasing).IsFalse();
        AssertThat(cover.Cover.GetParent()).IsEqual(BenchOf(runner).Stage);
        AssertThat(cover.Cover.GlobalTransform.Origin.DistanceTo(BackgroundPoint(runner).Origin)).IsLess(Tolerances.Placed);
    }

    [TestCase]
    public async Task Zooming_during_the_trip_ends_the_eyes_ease_and_the_trip_still_finishes()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var camera = CameraOf(runner);
        await TakeScrewsOut(runner);
        await DragCover(runner, at, PastTheEnd(cover));
        AssertThat(cover.Trip.Running).IsTrue();

        runner.SimulateMouseButtonPress(MouseButton.WheelUp);
        await runner.AwaitInputProcessed();
        var zoomed = camera.View!.Distance;
        await AwaitTrip(runner);

        // the player's zoom stands: the eye is not pulled back to where it was
        AssertThat(camera.View.Distance).IsEqualApprox(zoomed, Tolerances.Unmoved);
        AssertThat(cover.Cover.GetParent()).IsEqual(BenchOf(runner).Stage);
    }

    [TestCase]
    public async Task Turning_the_case_leaves_the_cover_in_the_background_where_it_is()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var bench = BenchOf(runner);
        await TakeCoverToBackground(runner, at);
        var benchModel = Nodes.Find<Node3D>(runner, "BenchModel");
        var lid = cover.Cover.GlobalTransform;
        var benchBefore = benchModel.GlobalTransform;
        var caseBefore = bench.CaseBody.GlobalTransform;
        var cameraBefore = CameraOf(runner).GlobalPosition;

        await TurnBy(runner, TurnAwayDegrees);
        await TurnBy(runner, TurnOnDegrees);

        AssertThat(bench.CaseBody.GlobalTransform).IsNotEqual(caseBefore);
        AssertThat(cover.Cover.GlobalTransform).IsEqual(lid);
        AssertThat(benchModel.GlobalTransform).IsEqual(benchBefore);
        AssertThat(CameraOf(runner).GlobalPosition.DistanceTo(cameraBefore)).IsLess(Tolerances.Unmoved);
    }

    [TestCase]
    public async Task The_cover_in_the_background_can_be_seen_and_is_named_when_hovered()
    {
        using var runner = SceneRunners.Load(MainScene);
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
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        AssertThat(HudOf(runner).LabelVisible).IsTrue();
        AssertThat(HudOf(runner).LabelText.Text).IsEqual("Cover");
    }

    [TestCase]
    public async Task Clicking_the_cover_in_the_background_brings_it_back_beside_the_case_lined_up_with_the_case_as_it_is_turned_now()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        var camera = CameraOf(runner);
        var body = BenchOf(runner).CaseBody;
        await TakeCoverToBackground(runner, at);
        await ZoomOutFully(runner);
        await TurnBy(runner, TurnBeforeFetchDegrees);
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
        AssertThat(camera.View.Distance).IsEqualApprox(before, Tolerances.Unmoved);
        AssertThat(cover.Trip.Detached).IsFalse();
        AssertThat(cover.State.IsAside).IsTrue();
        AssertThat(cover.Cover.GetParent()).IsEqual(body);
        // at its slide-off place on the rails' line, turned with the case as it is now
        var slide = body.ToGlobal(Outward * (float)cover.State.Travel);
        AssertThat(cover.Cover.GlobalPosition.DistanceTo(slide)).IsLess(Tolerances.Placed);
        AssertThat((cover.Cover.GlobalBasis.X - body.GlobalBasis.X).Length()).IsLess(Tolerances.Placed);
        AssertThat((cover.Cover.GlobalBasis.Y - body.GlobalBasis.Y).Length()).IsLess(Tolerances.Placed);
        AssertThat(cover.State.Position).IsEqual(cover.State.Travel);
    }

    [TestCase]
    public async Task Clicking_the_cover_in_the_background_with_the_screwdriver_chosen_is_refused_and_it_stays_there()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeCoverToBackground(runner, at);
        await ChooseScrewdriver(runner);
        await ZoomOutFully(runner);

        var onCover = PointOn(runner, cover.Cover);
        AssertThat(onCover is not null).IsTrue();
        await Drag(runner, MouseButton.Left, onCover!.Value, onCover.Value);
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(cover.Trip.Running).IsFalse();
        AssertThat(cover.Trip.CanFetch).IsTrue();
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.HandForCover.Reason());
    }

    [TestCase]
    public async Task With_the_screwdriver_chosen_a_press_and_drag_on_the_cover_leaves_it_where_it_was_and_says_to_pick_the_hand()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeScrewsOut(runner);
        await ChooseScrewdriver(runner);

        await DragCover(runner, at, CoverHelpers.PastTheEnd(cover) * HalfWay);
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(cover.Dragging).IsFalse();
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.HandForCover.Reason());
    }

    [TestCase]
    public async Task With_the_screwdriver_chosen_a_press_on_the_cover_does_not_turn_the_view()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var camera = CameraOf(runner);
        await ChooseScrewdriver(runner);
        var before = camera.GlobalTransform;

        await Drag(runner, MouseButton.Left, at, at + new Vector2(PanPixels, 0));
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(camera.GlobalTransform).IsEqual(before);
    }

    [TestCase]
    public async Task A_click_on_empty_bench_leaves_the_cover_in_the_background()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeCoverToBackground(runner, at);

        await Drag(runner, MouseButton.Left, EmptyBench, EmptyBench);
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(cover.Trip.Running).IsFalse();
        AssertThat(cover.Trip.CanFetch).IsTrue();
    }

    [TestCase]
    public async Task The_cover_travel_is_the_models_data()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var cover = CoverOf(runner);
        var node = new[] { cover.Cover }.Concat(Nodes.FindAll<Node3D>(cover.Cover, "*"))
            .First(n => ModelData.ParseCoverTravel(ModelExtras.Of(n)).IsValid);
        AssertThat(cover.State.Travel).IsEqual(ModelData.ParseCoverTravel(ModelExtras.Of(node)).Value);
    }

    [TestCase]
    public async Task Putting_the_cover_back_then_holding_on_each_empty_hole_puts_the_screws_back_and_closes_the_case()
    {
        using var runner = SceneRunners.Load(MainScene);
        var at = await ShowCover(runner);
        var cover = CoverOf(runner);
        await TakeCoverToBackground(runner, at);
        var tray = HudOf(runner).Tray;
        var holes = CaseHoles(runner);
        AssertThat(tray.Tray.Count).IsEqual(holes.Count);
        // with the cover off there is nothing to screw into
        AssertThat(holes.Any(h => h.Visible)).IsFalse();

        // click it in the background to bring it back beside the case, then drag it back on: take hold of it where it lies, and pull it towards the case
        await ZoomOutFully(runner);
        await FetchCover(runner);
        var aside = await ShowScrew(runner, cover.Cover);
        AssertThat(aside is not null).IsTrue();
        await DragCover(runner, aside!.Value, -1.0);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(cover.State.IsAside).IsFalse();
        AssertThat(cover.Cover.Position.Length()).IsLess(Tolerances.Computed);
        AssertThat(holes.All(h => h.Visible)).IsTrue();
        AssertThat(tray.Tray.Count).IsEqual(holes.Count);

        await ChooseScrewdriver(runner);
        for (var n = holes.Count; n > 0; n--)
        {
            var hole = holes.First(h => Nodes.ScrewViewOfHole(h).State.IsOut);
            var found = await ShowScrew(runner, hole);
            AssertThat(found is not null).IsTrue();
            runner.SimulateMouseMove(found!.Value);
            await runner.AwaitInputProcessed();
            await runner.SimulateFrames(TestFrames.SettleFrames);
            runner.SimulateMouseButtonPress(MouseButton.Left);
            await runner.AwaitInputProcessed();
            var holeView = Nodes.ScrewViewOfHole(hole);
            await Wait.Until(runner, () => holeView.State.IsRefitting, TestTimings.Beyond(Bench.HoldSeconds()), "the screw to start winding in");
            // still out of the case, the tray not yet down, the screw winding in
            AssertThat(tray.Tray.Count).IsEqual(n);
            await Wait.Until(runner, () => tray.Tray.Count == n - 1, TestTimings.Beyond(Bench.HoldSeconds()), "the screw to go back and leave the tray");
            runner.SimulateMouseButtonRelease(MouseButton.Left);
            await runner.AwaitInputProcessed();
            AssertThat(Nodes.ScrewViewOfHole(hole).State.IsOut).IsFalse();
            AssertThat(Nodes.ScrewViewOfHole(hole).Screw.Visible).IsTrue();
            AssertThat(hole.Visible).IsFalse();
        }

        // the case is closed again: no screw out, tray at 0, cover locked
        AssertThat(tray.Tray.Count).IsEqual(0);
        AssertThat(tray.Text.Text).IsEqual("Tray: 0");
        AssertThat(Screws(runner).All(s => Nodes.ScrewViewOf(s).State.Progress == 0.0)).IsTrue();
        AssertThat(cover.State.IsClosed).IsTrue();
        var shakes = cover.ShakeCount;
        await ChooseHand(runner);
        var again = await ShowScrew(runner, cover.Cover);
        await DragCover(runner, again!.Value, LockedDragMetres);
        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.ShakeCount).IsGreater(shakes);
    }

    [TestCase]
    public async Task Letting_go_of_a_put_back_early_leaves_the_hole_empty_and_the_tray_as_it_was()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeScrewsOut(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        await ChooseScrewdriver(runner);
        var hole = CaseHoles(runner)[0];
        var found = await ShowScrew(runner, hole);
        AssertThat(found is not null).IsTrue();
        runner.SimulateMouseMove(found!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        var view = Nodes.ScrewViewOfHole(hole);
        await Wait.Until(runner, () => view.State.IsRefitting, TestTimings.Beyond(Bench.HoldSeconds()), "the screw to start winding in");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(view.State.IsOut).IsTrue();
        AssertThat(view.State.IsRefitting).IsFalse();
        AssertThat(view.Screw.Visible).IsFalse();
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(Screws(runner).Count);
    }

    [TestCase]
    public async Task Holding_on_an_empty_hole_with_an_empty_tray_does_nothing()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeScrewsOut(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var tray = HudOf(runner).Tray.Tray;
        while (tray.TryTake())
        {
        }

        AssertThat(tray.Count).IsEqual(0);
        await ChooseScrewdriver(runner);
        var hole = CaseHoles(runner)[0];
        var found = await ShowScrew(runner, hole);
        AssertThat(found is not null).IsTrue();
        runner.SimulateMouseMove(found!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await PassHold(runner, "a full hold on a hole, with nothing in the tray to put back");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();

        var view = Nodes.ScrewViewOfHole(hole);
        AssertThat(view.State.IsOut).IsTrue();
        AssertThat(view.State.IsRefitting).IsFalse();
        AssertThat(tray.Count).IsEqual(0);
        AssertThat(HudOf(runner).Tray.Text.Text).IsEqual("Tray: 0");
    }

    [TestCase]
    public async Task With_no_tool_chosen_holding_on_an_empty_hole_does_nothing()
    {
        using var runner = SceneRunners.Load(MainScene);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        await TakeScrewsOut(runner);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        var hole = CaseHoles(runner)[0];
        var found = await ShowScrew(runner, hole);
        AssertThat(found is not null).IsTrue();
        runner.SimulateMouseMove(found!.Value);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        await PassHold(runner, "a full hold on a hole with no tool chosen");
        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
        AssertThat(HudOf(runner).Tray.Tray.Count).IsEqual(Screws(runner).Count);
        AssertThat(Nodes.ScrewViewOfHole(hole).State.IsOut).IsTrue();
    }

    [TestCase]
    public void The_click_is_a_short_sound_with_its_provenance_recorded()
    {
        var stream = GD.Load<AudioStream>(SoundPlayer.ClickPath);
        AssertThat(stream is not null).IsTrue();
        AssertThat(stream!.GetLength()).IsLess(ClickMaxSeconds);
        AssertThat(stream.GetLength()).IsGreater(0.0);

        var readme = File.ReadAllText(ProjectSettings.GlobalizePath("res://assets/sounds/README.md"));
        AssertThat(readme.Contains("click.wav")).IsTrue();
        AssertThat(readme.Contains("make_click.py")).IsTrue();
        AssertThat(readme.Contains("not from an existing game")).IsTrue();
        AssertThat(readme.Contains("Made for this project")).IsTrue();
        AssertThat(File.Exists(ProjectSettings.GlobalizePath("res://tools/make_click.py"))).IsTrue();
    }

    [TestCase]
    public async Task After_the_move_in_the_covers_trip_eases_the_eye_out_and_back_to_the_start_view()
    {
        using var runner = SceneRunners.Load(GameScene);
        await AcceptJob(runner);
        var view = CameraOf(runner).View!;
        var start = StartViewOf(runner);
        AssertThat(view.Distance).IsEqualApprox(start.Distance, Tolerances.Computed);

        await CardHelpers.TakeCoverOff(runner);
        AssertThat(CoverOf(runner).State.IsAside).IsTrue();
        AssertThat(view.IsEasing).IsFalse();
        AssertThat(view.IsMoving).IsFalse();
        AssertThat(view.Distance).IsEqualApprox(start.Distance, Tolerances.Computed);
        AssertThat(view.Elevation).IsEqualApprox(start.Elevation, Tolerances.Computed);
        AssertThat(view.Yaw).IsEqual(start.Yaw);
    }

    [TestCase]
    public async Task A_trip_that_begins_during_the_move_in_takes_over_and_ends_at_the_start_view()
    {
        using var runner = SceneRunners.Load(GameScene);
        var view = CameraOf(runner).View!;
        var start = StartViewOf(runner);
        var cover = CoverOf(runner);
        await AcceptJobMidMove(runner);
        await TakeScrewsOut(runner);
        AssertThat(view.IsMoving).OverrideFailureMessage("the move ended before the trip began").IsTrue();

        // the cover is pulled off while the view is still on its way in; then the camera runs again
        AssertThat(cover.State.Drag(cover.State.Travel + cover.State.Travel, locked: false)).IsEqual(CoverDragOutcome.SetAside);
        cover.Trip.SendToBackground();
        CameraOf(runner).SetProcess(true);
        await Wait.Until(runner, () => !cover.Trip.Running, CoverTripTimeout, "the cover to reach the background");
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(view.IsMoving).IsFalse();
        AssertThat(view.IsEasing).IsFalse();
        AssertThat(view.Distance).IsEqualApprox(start.Distance, Tolerances.Computed);
        AssertThat(view.Elevation).IsEqualApprox(start.Elevation, Tolerances.Computed);
        AssertThat(view.Yaw).IsEqual(start.Yaw);
    }
}
