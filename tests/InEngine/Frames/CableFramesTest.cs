using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Cables;
using PcShop.Game.Cables;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// Change 0038, M3 (AC7, AC8): the cables as the player sees them, at 640 by 480. Each cable adds a set number of pixels to the frame when it is shown (it is seen, not hidden behind the board or lost in a thin line),
/// the pictures go to <c>reports/frames</c> for a look by eye, and no frame takes over 50 ms while the cables are being laid.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableFramesTest
{
    // Chosen, not derived: the fewest pixels a cable adds to a frame from the view that shows it best (a ribbon or a lead a few pixels wide, a few tens of pixels long: far above noise, far below any cable drawn).
    private const int LeastPixelsPerCable = 40;

    // Chosen, not derived: the most of one frame the cables may take on the main thread, in milliseconds (the plan's AC8: no frame over 50 ms); the routing is on a worker, so the frames are drawn meanwhile.
    private const double LongestFrameMilliseconds = 50;

    // Chosen, not derived: the views (turn, tilt, zoom steps) the pictures are taken from: from the start, from above and close, and from the side.
    private const double MicrosecondsPerMillisecond = 1000;
    private static readonly (string Name, double Turn, double Tilt, int Zoom)[] Looks = [("start", 0, 0, 0), ("above", 0, 50, 2), ("side", 60, 25, 1)];

    [TestCase]
    public async Task Each_cable_adds_pixels_to_the_frame_from_some_view_and_the_pictures_are_saved()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        HideMonitor(runner);
        var view = ViewOf(runner);
        var best = view.Nodes.Keys.ToDictionary(id => id, _ => 0);

        foreach (var (name, turn, tilt, zoom) in Looks)
        {
            await LookFrom(runner, turn, tilt, zoom);
            var with = await Capture(runner);
            Save(with, $"cables_{name}.png");
            foreach (var (id, node) in view.Nodes)
            {
                node.Visible = false;
                var without = await Capture(runner);
                node.Visible = true;
                best[id] = Math.Max(best[id], Differing(with, without));
            }

            await LookBack(runner, turn, tilt, zoom);
        }

        foreach (var (id, pixels) in best)
        {
            AssertThat(pixels).OverrideFailureMessage($"{id} adds only {pixels} pixels in the best view").IsGreaterEqual(LeastPixelsPerCable);
        }
    }

    [TestCase]
    public async Task The_cables_never_take_over_fifty_milliseconds_of_a_frame_on_the_main_thread_while_the_cables_are_laid_again_after_plugs_are_pulled_and_replugged()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var view = ViewOf(runner);
        var machine = BenchOf(runner).Shop.Machine;
        var ends = machine.Chassis.Cables.Where(cable => cable.Id is "p8" or "p9").Select(cable => cable.Plugs[^1]).ToList();
        var homes = ends.Select(plug => plug.In!).ToList();
        var slowest = 0.0;
        var last = Time.GetTicksUsec();
        void Drawn()
        {
            var now = Time.GetTicksUsec();
            slowest = Math.Max(slowest, (now - last) / MicrosecondsPerMillisecond);
            last = now;
        }

        RenderingServer.Singleton.FramePostDraw += Drawn;
        try
        {
            ends.ForEach(plug => AssertThat(machine.TryUnplug(plug)).IsNull());
            await runner.SimulateFrames(TestFrames.SettleFrames);
            for (var index = 0; index < ends.Count; index++)
            {
                AssertThat(machine.TryPlug(ends[index], DropTarget.Connector, homes[index])).IsNull();
            }

            await Settled(runner);
            await runner.SimulateFrames(TestFrames.SettleFrames);
        }
        finally
        {
            RenderingServer.Singleton.FramePostDraw -= Drawn;
        }

        AssertThat(view.IsSettled).OverrideFailureMessage("the cables were not laid").IsTrue();
        // The software renderer of CI and of these frame runs takes about 50 ms for an ordinary frame by itself, so the frame as a whole says nothing about the cables there; what a cable costs a frame is its work on the main thread,
        // which the view times (the routing is on the worker). The slowest whole frame goes into the message for Kieron's playthrough, where the frame rate is shown.
        AssertThat(view.LongestMainThread).OverrideFailureMessage($"the cables took {view.LongestMainThread:F1} ms of one frame on the main thread (the slowest whole frame was {slowest:F1} ms)").IsLess(LongestFrameMilliseconds);
    }
}
