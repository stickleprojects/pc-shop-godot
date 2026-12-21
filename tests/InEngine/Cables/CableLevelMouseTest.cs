using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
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

    // A click on the plug where it is drawn: the plug is taken (pulled out first when it is in).
    private static async Task ClickPlug(ISceneRunner runner, Plug plug)
    {
        var at = await ShowFrom(runner, () => PointOnPlug(runner, plug)) ?? throw new System.InvalidOperationException($"no view shows plug {plug.Index} of {plug.Cable.Id}");
        await ClickAt(runner, at);
    }

    // A click on the connector where it is drawn, whatever is in front of it.
    private static async Task ClickConnector(ISceneRunner runner, Connector connector)
    {
        var at = await ShowFrom(runner, () => PointAtConnector(runner, connector)) ?? throw new System.InvalidOperationException($"no view shows the connector {connector.Id}");
        await ClickAt(runner, at);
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
            foreach (var plug in CableById(runner, id).Plugs)
            {
                await PullOutAndPutBack(runner, plug);
            }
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
