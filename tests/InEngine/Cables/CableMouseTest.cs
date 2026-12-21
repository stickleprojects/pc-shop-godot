using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using PcShop.Game.Cables;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;

namespace PcShop.Tests.Cables;

/// <summary>
/// Change 0038, M3 (AC3, AC4, AC11, engine halves): what the mouse reaches. A click on a plug pulls it out, a click on a connector puts it in, a click on the wrong kind shows its refusal, a click on a cable never opens the
/// hand view, and P8 and P9 plugged back in either order are both laid with the checker clean. The rules of what plugs where are the core suites'.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableMouseTest
{
    private const string P8 = "p8";
    private const string P9 = "p9";

    // A lit connector's mark is more opaque than this, a dim one less.
    private const float HalfSeeThrough = 0.5f;

    private static Cable CableById(ISceneRunner runner, string id) => BenchOf(runner).Shop.Machine.Chassis.Cables.Single(cable => cable.Id == id);

    private static Plug BoardEnd(Cable cable) => cable.Plugs[^1];

    // Pulls the board end of the cable out with two clicks as a player does (the plug, then empty space), leaving it hanging loose.
    private static async Task PullOut(ISceneRunner runner, Cable cable)
    {
        var plug = BoardEnd(cable);
        var at = await ShowFrom(runner, () => PointOnPlug(runner, plug)) ?? throw new System.InvalidOperationException($"no view shows the board end of {cable.Id}");
        await ClickAt(runner, at);
        AssertThat(ViewOf(runner).Plug.Held).IsEqual(plug);
        await ClickAt(runner, PcShop.Tests.Support.BenchPoints.EmptyBench);
        AssertThat(plug.IsPluggedIn).OverrideFailureMessage($"{cable.Id} is still plugged in").IsFalse();
        AssertThat(ViewOf(runner).Plug.Held is null).OverrideFailureMessage("a plug is still held after dropping it").IsTrue();
    }

    // Takes the loose end of the cable and drops it on the connector it came from, aiming at the connector as a player does: where it is drawn, whatever lies in front of it.
    private static async Task PlugBack(ISceneRunner runner, Cable cable)
    {
        var plug = BoardEnd(cable);
        var home = plug.Home ?? throw new System.InvalidOperationException("the plug has no home");
        var at = await ShowFrom(runner, () => PointOnPlug(runner, plug)) ?? throw new System.InvalidOperationException($"no view shows the loose end of {cable.Id}");
        await ClickAt(runner, at);
        var onto = await ShowFrom(runner, () => PointAtConnector(runner, home)) ?? throw new System.InvalidOperationException($"no view shows the connector of {cable.Id}");
        await ClickAt(runner, onto);
        AssertThat(plug.In).OverrideFailureMessage($"{cable.Id} did not plug back in: {BenchOf(runner).CableClicks!.LastRefusal}").IsEqual(home);
    }

    private static async Task AssertLaidClean(ISceneRunner runner)
    {
        await Settled(runner);
        var view = ViewOf(runner);
        AssertThat(view.Unrouted.Count).OverrideFailureMessage("unrouted: " + string.Join("; ", view.Unrouted.Select(entry => $"{entry.Key}: {entry.Value}"))).IsEqual(0);
        var report = CableCheck.Evaluate([.. view.Laid.Values], view.Space.PartBoxes(), view.Space.Bounds());
        AssertThat(report.IsClean).OverrideFailureMessage($"the cables do not check clean: {report}").IsTrue();
    }

    [TestCase]
    public async Task P8_then_P9_pulled_out_and_plugged_back_by_the_mouse_are_laid_clean()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var p8 = CableById(runner, P8);
        var p9 = CableById(runner, P9);

        await PullOut(runner, p8);
        await PullOut(runner, p9);
        await PlugBack(runner, p8);
        await PlugBack(runner, p9);

        await AssertLaidClean(runner);
    }

    [TestCase]
    public async Task P9_then_P8_pulled_out_and_plugged_back_by_the_mouse_are_laid_clean()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var p8 = CableById(runner, P8);
        var p9 = CableById(runner, P9);

        await PullOut(runner, p9);
        await PullOut(runner, p8);
        await PlugBack(runner, p9);
        await PlugBack(runner, p8);

        await AssertLaidClean(runner);
    }

    [TestCase]
    public async Task A_plug_dropped_on_a_connector_of_the_wrong_kind_stays_held_loose_and_the_message_line_says_why()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var p8 = CableById(runner, P8);
        var wrong = BenchOf(runner).Shop.Machine.Chassis.HardDisks[0].Connectors.First(connector => connector.Kind != BoardEnd(p8).Kind);

        await PullOut(runner, p8);
        var plug = BoardEnd(p8);
        var at = await ShowFrom(runner, () => PointOnPlug(runner, plug)) ?? throw new System.InvalidOperationException("no view shows the loose plug");
        await ClickAt(runner, at);
        var onto = await ShowFrom(runner, () => PointOnConnector(runner, wrong)) ?? throw new System.InvalidOperationException("no view shows the disk's connector");
        await ClickAt(runner, onto);

        AssertThat(plug.IsPluggedIn).IsFalse();
        var mouse = BenchOf(runner).CableClicks!;
        AssertThat(mouse.LastRefusal is not null).OverrideFailureMessage("the drop on the wrong kind was not refused").IsTrue();
        AssertThat(HudOf(runner).Message.Text.Text.Length > 0).IsTrue();
    }

    [TestCase]
    public async Task A_click_on_a_cable_with_the_hand_never_opens_the_hand_view()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var p8 = CableById(runner, P8);
        var at = await ShowFrom(runner, () => PointOnPlug(runner, BoardEnd(p8))) ?? throw new System.InvalidOperationException("no view shows the plug");

        await ClickAt(runner, at);

        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("the hand view opened on a cable").IsFalse();
        AssertThat(ViewOf(runner).Plug.Held).IsEqual(BoardEnd(p8));
    }

    [TestCase]
    public async Task While_a_plug_is_held_the_pointer_is_a_plug_the_parts_hover_is_off_and_only_the_connectors_it_fits_are_lit()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var view = ViewOf(runner);
        var toolbar = HudOf(runner).Toolbar;
        var p9 = CableById(runner, P9);

        await PullOut(runner, p9);
        var at = await ShowFrom(runner, () => PointOnPlug(runner, BoardEnd(p9))) ?? throw new System.InvalidOperationException("no view shows the loose end of p9");
        await ClickAt(runner, at);

        AssertThat(toolbar.CursorTexture?.ResourcePath).IsEqual(PcShop.Game.Workbench.Toolbar.PlugCursorPath);
        AssertThat(PickerOf(runner).HoveredPart is null).OverrideFailureMessage("a part is hovered while a plug is held").IsTrue();
        AssertThat(HudOf(runner).Message.Text.Text).IsEqual(CableMouse.HoldingText + p9.Name + CableMouse.HeldText);
        AssertThat(view.Marks.Count).IsEqual(view.Space.Connectors.Count());
        var lit = view.Marks.Where(mark => ((StandardMaterial3D)mark.Value.MaterialOverride).AlbedoColor.A > HalfSeeThrough).Select(mark => mark.Key).ToList();
        AssertThat(lit.Count).IsEqual(1);
        AssertThat(lit[0]).IsEqual(BoardEnd(p9).Home);

        await ClickAt(runner, await ShowFrom(runner, () => PointAtConnector(runner, BoardEnd(p9).Home!)) ?? throw new System.InvalidOperationException("no view shows the P9 connector"));

        AssertThat(BoardEnd(p9).In).IsEqual(BoardEnd(p9).Home);
        AssertThat(toolbar.CursorTexture is null).OverrideFailureMessage("the plug cursor stayed after the plug went in").IsTrue();
        AssertThat(view.Marks.Count).IsEqual(0);
    }
}
