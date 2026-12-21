using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;
using static PcShop.Tests.Support.FrameHelpers;

namespace PcShop.Tests.Frames;

/// <summary>
/// Change 0038, M3 (Kieron, 21 Dec 2026): his playthrough steps at hint level 1 on the first job with the cover off, played through the real mouse input, with a picture after each step in
/// <c>reports/frames</c> (<c>cablesplay_NN_*.png</c>) for a look by eye: the plugs pulled and let go of, the wrong-block drops refused with their reason, the plugs put back in either order, the drive lead's
/// plugs and the ribbons' ends pulled and put back, the fixed supply end, and the two ribbons pulled with the power on. The rules are the core suites'; the checks here are that each step's result holds
/// and every cable is laid, and the pictures are what the eye judges.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableLevelPlaythroughFramesTest
{
    // The first job has a hard disk and a floppy drive.
    private const int DrivesOfTheFirstJob = 2;

    private static Cable CableById(ISceneRunner runner, string id) => BenchOf(runner).Shop.Machine.Chassis.Cables.Single(cable => cable.Id == id);

    private sealed class Shots
    {
        public int Taken { get; set; }
    }

    private static async Task Step(ISceneRunner runner, Shots shots, string name)
    {
        await Settled(runner);
        shots.Taken++;
        Save(await Capture(runner), $"cablesplay_{shots.Taken:D2}_{name}.png");
    }

    private static async Task Pull(ISceneRunner runner, Plug plug)
    {
        await ClickPlug(runner, plug);
        await ClickAt(runner, BenchPoints.EmptyBench);
        AssertThat(plug.IsPluggedIn).OverrideFailureMessage($"{plug.Cable.Id} plug {plug.Index} is still in").IsFalse();
    }

    private static async Task PutIn(ISceneRunner runner, Plug plug, Connector connector)
    {
        await ClickPlug(runner, plug);
        await ClickConnector(runner, connector);
        AssertThat(plug.In).OverrideFailureMessage($"{plug.Cable.Id} plug {plug.Index} did not go in: {BenchOf(runner).CableClicks!.LastRefusal}").IsEqual(connector);
    }

    [TestCase]
    public async Task Kieron_s_playthrough_steps_at_hint_level_one_are_played_with_the_mouse_and_a_picture_is_saved_after_each()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var shots = new Shots();
        await Step(runner, shots, "start");
        var (p8, p9) = (CableById(runner, "p8").Plugs[^1], CableById(runner, "p9").Plugs[^1]);
        var (home8, home9) = (p8.In!, p9.In!);

        // P9 pulled and let go of, then P8
        await ClickPlug(runner, p9);
        await Step(runner, shots, "p9_held");
        await ClickAt(runner, BenchPoints.EmptyBench);
        await Step(runner, shots, "p9_dropped");
        await Pull(runner, p8);
        await Step(runner, shots, "p8_dropped");

        // each dropped on the other's block: refused with its reason, resting by its own
        foreach (var (plug, wrong, name) in new[] { (p8, home9, "p8_on_p9_block"), (p9, home8, "p9_on_p8_block") })
        {
            await ClickPlug(runner, plug);
            await ClickConnector(runner, wrong);
            AssertThat(plug.IsPluggedIn).IsFalse();
            AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.WrongKind.Reason());
            await Step(runner, shots, name);
        }

        // each in its own block, P8 then P9, and then both out and P9 then P8
        await PutIn(runner, p8, home8);
        await Step(runner, shots, "p8_in");
        await PutIn(runner, p9, home9);
        await Step(runner, shots, "p9_in");
        await Pull(runner, p8);
        await Pull(runner, p9);
        await Step(runner, shots, "both_out");
        await PutIn(runner, p9, home9);
        await Step(runner, shots, "p9_in_first");
        await PutIn(runner, p8, home8);
        await Step(runner, shots, "p8_in_second");

        // the drive lead's plugs for the hard disk and the floppy, let go of on a part and put back
        var lead = CableById(runner, "drive-power");
        foreach (var plug in lead.Plugs.Skip(1))
        {
            var home = plug.In!;
            await ClickPlug(runner, plug);
            var onAPart = await ShowFrom(runner, () => PointOnBarePart(runner, plug.Kind)) ?? throw new System.InvalidOperationException("no view shows a bare part");
            await ClickAt(runner, onAPart);
            AssertThat(plug.IsPluggedIn).IsFalse();
            await Step(runner, shots, $"drive_lead_plug{plug.Index}_on_a_part");
            await PutIn(runner, plug, home);
            await Step(runner, shots, $"drive_lead_plug{plug.Index}_back");
        }

        // each ribbon's two ends
        foreach (var id in new[] { "floppy-ribbon", "disk-ribbon" })
        {
            foreach (var plug in CableById(runner, id).Plugs)
            {
                var home = plug.In!;
                await Pull(runner, plug);
                await Step(runner, shots, $"{id}_end{plug.Index}_out");
                await PutIn(runner, plug, home);
                await Step(runner, shots, $"{id}_end{plug.Index}_back");
            }
        }

        // a click on a supply end says it is fixed
        foreach (var id in new[] { "p8", "p9", "drive-power" })
        {
            await ClickPlug(runner, CableById(runner, id).Plugs[0]);
            AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.PlugFixed.Reason());
            await Step(runner, shots, $"{id}_supply_end_fixed");
        }

        // both ribbons pulled
        foreach (var id in new[] { "floppy-ribbon", "disk-ribbon" })
        {
            await Pull(runner, CableById(runner, id).Plugs[^1]);
        }

        await Step(runner, shots, "both_ribbons_out");
    }

    // Both ribbons out (pulled with the mouse in the test above), the power on: the monitor, seen from the start view with the panels out of the way, shows each drive as not found.
    [TestCase]
    public async Task With_both_ribbons_out_and_the_power_on_the_monitor_picture_shows_two_not_found_lines()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await StartAt.CardSwapped(runner);
        foreach (var id in new[] { "floppy-ribbon", "disk-ribbon" })
        {
            AssertThat(BenchOf(runner).Shop.Machine.TryUnplug(CableById(runner, id).Plugs[^1])).IsNull();
        }

        await StartAt.PoweredOn(runner);
        var bench = BenchOf(runner);
        var post = bench.Shop.Data.Post;
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.EndsWith(post.Prompt, System.StringComparison.Ordinal), TestTimings.Beyond(post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds)), "the prompt");
        HideJobPanels(runner);
        Save(await Capture(runner), "cablesplay_28_power_on_monitor.png");
        var notFound = bench.MonitorDisplay.Text.Split('\n').Count(line => line.Contains("not found", System.StringComparison.OrdinalIgnoreCase));
        AssertThat(notFound).OverrideFailureMessage(bench.MonitorDisplay.Text).IsEqual(DrivesOfTheFirstJob);
    }
}
