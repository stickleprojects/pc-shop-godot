using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Controller;
using PcShop.Game.Chassis;
using PcShop.Game.Workbench;
using PcShop.Presentation;
using static PcShop.Tests.Support.BenchHelpers;

namespace PcShop.Tests.Support;

/// <summary>Dragging the cover along its rails with the mouse, as CoverTest and FullLoopTest do.</summary>
public static class CoverHelpers
{
    /// <summary>The way out along the rails, in the case's own space.</summary>
    public static readonly Vector3 Outward = new(0, 0, -1);

    // Chosen, not derived: how far the pointer moves between two mouse events of a drag, in metres of slide, small
    // enough that the cover follows each step.
    private const double DragStepMetres = 0.03;

    // Chosen, not derived: how far past the end of the rails a pull goes, in metres, so it counts as setting the cover aside.
    private const double OverPullMetres = 0.5;

    /// <summary>A slide, from the closed cover, that goes beyond the end of the rails.</summary>
    public static double PastTheEnd(CoverView cover) => cover.State.Travel + OverPullMetres;

    /// <summary>The cover's view.</summary>
    public static CoverView CoverOf(ISceneRunner runner) => BenchOf(runner).CoverControl;

    /// <summary>The pointer's step, in frame pixels, for a slide of one metre along the rails at the cover's place now (as the eye sees them).</summary>
    public static (Vector2 Direction, double PixelsPerMetre) RailsOnScreen(ISceneRunner runner)
    {
        var body = BenchOf(runner).CaseBody;
        var camera = CameraOf(runner);
        var origin = body.ToGlobal(Outward * (float)CoverOf(runner).State.Position);
        var rails = body.GlobalBasis * Outward;
        var a = camera.UnprojectPosition(origin);
        var b = camera.UnprojectPosition(origin + (rails * RailProjection.RulerMetres));
        return ((b - a).Normalized(), System.Math.Max((b - a).Length() / RailProjection.RulerMetres, RailProjection.MinPixelsPerMetre));
    }

    /// <summary>Presses on the cover, moves the pointer as far as it takes to slide the cover by <paramref name="metres"/> (back is positive), and lets go.</summary>
    public static async Task DragCover(ISceneRunner runner, Vector2 pressAt, double metres)
    {
        runner.SimulateMouseMove(pressAt);
        await runner.AwaitInputProcessed();
        await runner.SimulateFrames(TestFrames.SettleFrames);
        runner.SimulateMouseButtonPress(MouseButton.Left);
        await runner.AwaitInputProcessed();
        var steps = (int)System.Math.Ceiling(System.Math.Abs(metres) / DragStepMetres);
        var at = pressAt;
        for (var i = 0; i < steps; i++)
        {
            var (direction, pixelsPerMetre) = RailsOnScreen(runner);
            // steps is at least 1 inside the loop, so the division is safe
            at += direction * (float)(pixelsPerMetre * metres / steps);
            runner.SimulateMouseMove(at);
            await runner.AwaitInputProcessed();
        }

        runner.SimulateMouseButtonRelease(MouseButton.Left);
        await runner.AwaitInputProcessed();
    }

    /// <summary>
    /// With the screwdriver in hand, undoes every screw of the case by a real hold on each (the pointer arrives, the button goes down,
    /// the hold runs its time), waits for each to land in the tray, and puts the screwdriver back.
    /// </summary>
    public static async Task UndoCoverScrewsByHand(ISceneRunner runner)
    {
        await CardHelpers.ToggleScrewdriver(runner);
        foreach (var screw in Screws(runner))
        {
            var view = Nodes.ScrewViewOf(screw);
            var before = HudOf(runner).Tray.Tray.Count;
            var at = await ShowPart(runner, screw) ?? throw new System.InvalidOperationException("no view of the case shows a cover screw");
            await CardHelpers.PressAt(runner, at);
            await Wait.Until(runner, () => view.State.IsOut, TestTimings.Beyond(Bench.HoldSeconds()), "a cover screw to come out");
            await CardHelpers.Release(runner);
            await Wait.Until(runner, () => HudOf(runner).Tray.Tray.Count == before + 1, TestTimings.Beyond(ScrewDrop.DefaultSeconds), "the screw to land in the tray");
        }

        await CardHelpers.ToggleScrewdriver(runner);
    }

    /// <summary>Turns the case to show the cover's length, drags it past the end of its rails and waits for its trip to the background to end.</summary>
    public static async Task DragCoverOff(ISceneRunner runner)
    {
        var view = CoverOf(runner);
        await TurnBy(runner, SideTurnDegrees);
        var at = await ShowPart(runner, view.Cover) ?? throw new System.InvalidOperationException("no view of the case shows the cover");
        await DragCover(runner, at, PastTheEnd(view));
        await Wait.Until(runner, () => view.State.IsAside, TestTimings.Slack, "the cover to be set aside");
        await Wait.Until(runner, () => !view.Trip.Running, CoverTripTimeout, "the cover to reach the background");
        await runner.SimulateFrames(TestFrames.SettleFrames);
    }

    /// <summary>Waits for the cover's trip (the eye easing out, the cover travelling, the eye easing back) to end.</summary>
    /// <param name="runner">The scene runner of the bench.</param>
    /// <returns>The eye's distance when the cover began to travel, or NaN when it never did.</returns>
    public static async Task<double> AwaitTrip(ISceneRunner runner)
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

    /// <summary>Clicks the cover where it rests in the background (the pointer is put on the cover, as a player does) and waits for it to come back.</summary>
    /// <param name="runner">The scene runner of the bench.</param>
    /// <returns>The eye's distance when the cover began to travel.</returns>
    public static async Task<double> FetchCover(ISceneRunner runner)
    {
        var cover = CoverOf(runner);
        var at = PointOn(runner, cover.Cover) ?? throw new System.InvalidOperationException("the cover in the background cannot be seen");
        await Drag(runner, MouseButton.Left, at, at);
        if (!cover.Trip.Running)
        {
            throw new System.InvalidOperationException("clicking the cover did not start its trip back");
        }

        return await AwaitTrip(runner);
    }

    /// <summary>
    /// With the screwdriver in hand, does up one screw at its empty hole by a real hold: the pointer arrives, the button goes down, the screw winds in,
    /// and the button is let go once it is in.
    /// </summary>
    /// <param name="runner">The scene runner of the bench.</param>
    /// <param name="hole">The empty-hole marker of a cover screw that is out.</param>
    /// <param name="whileWinding">What to check while the screw is winding in, before the tray has given it up; null for nothing.</param>
    public static async Task PutBackScrew(ISceneRunner runner, Node3D hole, System.Action? whileWinding = null)
    {
        var holeView = Nodes.ScrewViewOfHole(hole);
        var tray = HudOf(runner).Tray.Tray;
        var before = tray.Count;
        var found = await ShowScrew(runner, hole) ?? throw new System.InvalidOperationException("no view of the case shows an empty screw hole");
        await CardHelpers.PressAt(runner, found);
        await Wait.Until(runner, () => holeView.State.IsRefitting, TestTimings.Beyond(Bench.HoldSeconds()), "the screw to start winding in");
        whileWinding?.Invoke();
        await Wait.Until(runner, () => tray.Count == before - 1, TestTimings.Beyond(Bench.HoldSeconds()), "the screw to go back and leave the tray");
        await CardHelpers.Release(runner);
    }

    /// <summary>
    /// Closes the case the way a player does, through the mouse alone, from a case with the cover set aside in the background and every screw out:
    /// fetches the cover, drags it back on, and does up each screw with the screwdriver, which it then puts down.
    /// </summary>
    /// <param name="runner">The scene runner of the bench.</param>
    public static async Task CloseCaseByHand(ISceneRunner runner)
    {
        var cover = CoverOf(runner);
        await ZoomOutFully(runner);
        await FetchCover(runner);
        var aside = await ShowPart(runner, cover.Cover) ?? throw new System.InvalidOperationException("no view of the case shows the cover beside it");
        await DragCover(runner, aside, -1.0);
        await runner.SimulateFrames(TestFrames.SettleFrames);
        if (!cover.State.IsClosed)
        {
            throw new System.InvalidOperationException("the cover did not slide back onto the case");
        }

        await CardHelpers.ToggleScrewdriver(runner);
        foreach (var hole in CaseHoles(runner).Where(h => Nodes.ScrewViewOfHole(h).State.IsOut).ToList())
        {
            await PutBackScrew(runner, hole);
        }

        await CardHelpers.ToggleScrewdriver(runner);
    }
}
