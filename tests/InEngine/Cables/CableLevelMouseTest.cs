using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Bios;
using PcShop.Core.Cables;
using PcShop.Core.Jobs;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;
using static PcShop.Tests.Support.CardHelpers;

namespace PcShop.Tests.Cables;

/// <summary>
/// Change 0038, M3 (Kieron, 21 Dec 2026, after his playthrough): the first job at a cable level played with the mouse through the real input. Every plug of every cable is pulled out by a click on it
/// and put back by a click on its connector where it is drawn, with every cable laid and the check clean after each step; a power-on pull and a wrong-kind drop show their reasons; and the job, fixed
/// and closed, is handed back with every item ticked. The rules (which plug fits, where a loose plug hangs, the routes) are the core suites'; this shows that the mouse reaches them in the game.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableLevelMouseTest
{
    private static readonly string[] CableIds = ["p8", "p9", "drive-power", "floppy-ribbon", "disk-ribbon"];

    private static Cable CableById(ISceneRunner runner, string id) => BenchOf(runner).Shop.Machine.Chassis.Cables.Single(cable => cable.Id == id);

    private static async Task AssertLaidClean(ISceneRunner runner, string step)
    {
        await Settled(runner);
        var view = ViewOf(runner);
        var places = string.Join("; ", BenchOf(runner).Shop.Machine.Chassis.Cables.SelectMany(cable => cable.Plugs.Select(plug => $"{cable.Id}[{plug.Index}] {(plug.IsPluggedIn ? "in" : view.Root.GetParent<Node3D>().GlobalTransform.AffineInverse() * view.WorldPlace(plug))}")));
        AssertThat(view.Unrouted.Count).OverrideFailureMessage($"{step}: unrouted: " + string.Join("; ", view.Unrouted.Select(entry => $"{entry.Key}: {entry.Value}")) + " | plugs: " + places).IsEqual(0);
        AssertThat(view.Laid.Count).OverrideFailureMessage($"{step}: not every cable is laid").IsEqual(BenchOf(runner).Shop.Machine.Chassis.Cables.Count);
        var report = CableCheck.Evaluate([.. view.Laid.Values], view.Space.PartBoxes(), view.Space.Bounds());
        AssertThat(report.IsClean).OverrideFailureMessage($"{step}: the cables do not check clean: {report}").IsTrue();
    }

    private static async Task PullOutAndPutBack(ISceneRunner runner, Plug plug)
    {
        var home = plug.In ?? throw new System.InvalidOperationException($"{plug.Cable.Id} plug {plug.Index} is not in");
        var step = $"{plug.Cable.Id} plug {plug.Index}";
        await ClickPlug(runner, plug);
        AssertThat(ViewOf(runner).Plug.Held).IsEqual(plug);
        await ClickAt(runner, BenchPoints.EmptyBench);
        AssertThat(plug.IsPluggedIn).OverrideFailureMessage($"{step} is still in").IsFalse();
        await AssertLaidClean(runner, step + " pulled out");

        await ClickPlug(runner, plug);
        await ClickConnector(runner, home);
        AssertThat(plug.In).OverrideFailureMessage($"{step} did not go back: {BenchOf(runner).CableClicks!.LastRefusal}").IsEqual(home);
        await AssertLaidClean(runner, step + " put back");
    }

    [TestCase]
    public async Task Every_plug_of_every_cable_pulled_out_and_put_back_by_the_mouse_leaves_every_cable_laid_clean()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await AssertLaidClean(runner, "at the start");

        foreach (var id in CableIds)
        {
            foreach (var plug in CableById(runner, id).Plugs.Where(plug => !plug.IsFixed))
            {
                await PullOutAndPutBack(runner, plug);
            }
        }
    }

    // How near, in metres, a plug that is plugged in is drawn to its connector's point.
    // The first job has a hard disk and a floppy drive.
    private const int DrivesOfTheFirstJob = 2;

    private const float AtTheConnector = 0.005f;

    // How far, in metres, a plug that is let go of rests from its own connector at most: the loose lift, and a little more.
    private const float RestsBeside = CablePlace.LooseLift + 0.02f;

    [TestCase]
    public async Task A_click_on_the_supply_end_of_a_power_lead_pulls_nothing_and_says_the_end_is_fixed()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);

        foreach (var id in new[] { "p8", "p9", "drive-power" })
        {
            var plug = CableById(runner, id).Plugs[0];
            await ClickPlug(runner, plug);

            AssertThat(plug.IsPluggedIn).OverrideFailureMessage($"{id}: the fixed supply end came out").IsTrue();
            AssertThat(ViewOf(runner).Plug.Held is null).OverrideFailureMessage($"{id}: a fixed end is held").IsTrue();
            AssertThat(BenchOf(runner).CableClicks!.LastRefusal).IsEqual(Refusal.PlugFixed);
            AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.PlugFixed.Reason());
        }
    }

    // Kieron's playthrough, 21 Dec 2026: the board's two power plugs pulled and let go of, then each dropped on the other's block (refused, with its reason, resting by its own connector, never
    // "plugged" beside the block), then put in the right block, in either order: each ends at its connector.
    [TestCase(false)]
    [TestCase(true)]
    public async Task The_board_s_power_plugs_dropped_on_each_other_s_block_are_refused_and_rest_by_their_own_and_go_into_their_own_in_either_order(bool p9First)
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var (p8, p9) = (CableById(runner, "p8").Plugs[^1], CableById(runner, "p9").Plugs[^1]);
        var (home8, home9) = (p8.In!, p9.In!);
        foreach (var plug in new[] { p8, p9 })
        {
            await ClickPlug(runner, plug);
            await ClickAt(runner, BenchPoints.EmptyBench);
            AssertThat(plug.IsPluggedIn).IsFalse();
        }

        foreach (var (plug, wrong, own) in new[] { (p8, home9, home8), (p9, home8, home9) })
        {
            await ClickPlug(runner, plug);
            await ClickConnector(runner, wrong);

            AssertThat(plug.IsPluggedIn).OverrideFailureMessage($"{plug.Cable.Id} is plugged in the wrong block").IsFalse();
            AssertThat(BenchOf(runner).CableClicks!.LastRefusal).IsEqual(Refusal.WrongKind);
            AssertThat(HudOf(runner).Message.Text.Text).IsEqual(Refusal.WrongKind.Reason());
            await Settled(runner);
            var rests = WorldPoint(runner, own).DistanceTo(ViewOf(runner).WorldPlace(plug));
            AssertThat(rests).OverrideFailureMessage($"{plug.Cable.Id} rests {rests} m from its own connector").IsLess(RestsBeside);
        }

        foreach (var (plug, own) in p9First ? new[] { (p9, home9), (p8, home8) } : new[] { (p8, home8), (p9, home9) })
        {
            await ClickPlug(runner, plug);
            await ClickConnector(runner, own);

            AssertThat(plug.In).OverrideFailureMessage($"{plug.Cable.Id} did not go in: {BenchOf(runner).CableClicks!.LastRefusal}").IsEqual(own);
            await AssertLaidClean(runner, $"{plug.Cable.Id} plugged in its own block");
            var apart = WorldPoint(runner, own).DistanceTo(ViewOf(runner).WorldPlace(plug));
            AssertThat(apart).OverrideFailureMessage($"{plug.Cable.Id} is drawn {apart} m from its connector").IsLess(AtTheConnector);
        }
    }

    // Kieron's playthrough, seen in the frame test's pictures: the line that says "Holding <cable>: click a connector" stayed up for its few seconds after the plug was put in.
    [TestCase]
    public async Task Once_a_plug_is_put_in_or_let_go_of_the_message_line_no_longer_says_it_is_held()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var plug = CableById(runner, "p9").Plugs[^1];
        var home = plug.In!;
        await ClickPlug(runner, plug);
        AssertThat(HudOf(runner).Message.Text.Text).StartsWith(PcShop.Game.Cables.CableMouse.HoldingText);

        await ClickConnector(runner, home);

        AssertThat(plug.In).IsEqual(home);
        AssertThat(HudOf(runner).Message.Text.Text.StartsWith(PcShop.Game.Cables.CableMouse.HoldingText, System.StringComparison.Ordinal)).OverrideFailureMessage("the plug is in but the line says " + HudOf(runner).Message.Text.Text).IsFalse();
        await ClickPlug(runner, plug);
        await ClickAt(runner, BenchPoints.EmptyBench);
        AssertThat(HudOf(runner).Message.Text.Text.StartsWith(PcShop.Game.Cables.CableMouse.HoldingText, System.StringComparison.Ordinal)).OverrideFailureMessage("the plug is let go of but the line says " + HudOf(runner).Message.Text.Text).IsFalse();
    }

    // Kieron's playthrough: the hard disk's plug and the floppy's plug partway along the drive lead, each pulled, let go of on another part (put down where it was let go), and put back.
    [TestCase]
    public async Task The_drive_lead_s_plugs_for_the_hard_disk_and_the_floppy_let_go_of_on_a_part_are_still_drawn_and_go_back_in()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var lead = CableById(runner, "drive-power");

        foreach (var plug in lead.Plugs.Skip(1))
        {
            var home = plug.In!;
            await ClickPlug(runner, plug);
            var onAPart = await ShowFrom(runner, () => PointOnBarePart(runner, plug.Kind)) ?? throw new System.InvalidOperationException("no view shows a bare part");
            await ClickAt(runner, onAPart);
            AssertThat(plug.IsPluggedIn).IsFalse();
            AssertThat(HudOf(runner).Message.Text.Text).OverrideFailureMessage("not put down on the part").IsEqual(lead.Name + PcShop.Game.Cables.CableMouse.MovedText);
            await AssertLaidClean(runner, $"drive lead plug {plug.Index} let go on a part");
            AssertThat(PcShop.Tests.Support.Nodes.Find<MeshInstance3D>(ViewOf(runner).Nodes[lead.Id], $"Plug_{plug.Index}")).OverrideFailureMessage($"drive lead plug {plug.Index} is not drawn").IsNotNull();

            await ClickPlug(runner, plug);
            await ClickConnector(runner, home);
            AssertThat(plug.In).OverrideFailureMessage($"drive lead plug {plug.Index} did not go back: {BenchOf(runner).CableClicks!.LastRefusal}").IsEqual(home);
            await AssertLaidClean(runner, $"drive lead plug {plug.Index} put back");
        }
    }

    // Kieron: "it should still post and report those as failing": both drives' ribbons pulled with the mouse, the machine started, and the monitor shows the rest of POST with each drive's own not-found line.
    [TestCase]
    public async Task With_both_drives_ribbons_pulled_the_machine_still_posts_and_the_monitor_shows_each_drive_as_not_found()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await StartAt.CardSwapped(runner);
        foreach (var id in new[] { "floppy-ribbon", "disk-ribbon" })
        {
            await ClickPlug(runner, CableById(runner, id).Plugs[^1]);
            await ClickAt(runner, BenchPoints.EmptyBench);
        }

        await StartAt.PoweredOn(runner);
        var bench = BenchOf(runner);
        var post = bench.Shop.Data.Post;
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.EndsWith(post.Prompt, System.StringComparison.Ordinal), TestTimings.Beyond(post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds)), "the prompt");

        var shown = post.For(bench.Shop.Machine.Chassis.HardDisks, bench.Shop.Machine.Chassis.FloppyDrives).DriveLines!;
        AssertThat(shown.Count).IsEqual(DrivesOfTheFirstJob);
        foreach (var line in post.DriveLines!)
        {
            AssertThat(bench.MonitorDisplay.Text.Contains(line.NotFound.Replace(PostScreen.DiskPlaceholder, line.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)).Replace(PostScreen.FloppyPlaceholder, line.Number.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.StringComparison.Ordinal)).OverrideFailureMessage(bench.MonitorDisplay.Text).IsTrue();
        }
    }

    [TestCase]
    public async Task With_the_power_on_a_plug_is_not_pulled_and_the_message_line_says_why()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await StartAt.PoweredOn(runner);
        var plug = CableById(runner, "p9").Plugs[^1];

        await ClickPlug(runner, plug);

        AssertThat(plug.IsPluggedIn).IsTrue();
        AssertThat(BenchOf(runner).CableClicks!.LastRefusal).IsEqual(Refusal.PowerMustBeOff);
        AssertThat(HudOf(runner).Message.Text.Text.Length > 0).IsTrue();
    }

    [TestCase]
    public async Task The_job_fixed_with_the_cables_pulled_and_put_back_and_closed_is_handed_back_with_every_item_ticked()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        foreach (var id in new[] { "p9", "p8" })
        {
            await PullOutAndPutBack(runner, CableById(runner, id).Plugs[^1]);
        }

        await StartAt.CardSwapped(runner);
        await StartAt.PoweredOn(runner);
        BenchOf(runner).Shop.Machine.PowerOff();
        await CloseCase(runner);
        await Click(runner, HudOf(runner).Ticket.HandBack);
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(BenchOf(runner).Shop.Job.State).IsEqual(JobState.Closed);
        AssertThat(HudOf(runner).Ticket.Marks.All(mark => mark.Mark == CriterionMark.Met)).OverrideFailureMessage("not every item is ticked").IsTrue();
    }
}
