using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Core.Bios;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Domain.Cables;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;

namespace PcShop.Tests.Cables;

/// <summary>
/// Change 0038, the playtest plan (changes/0038-cables/playtest-plan.md) played with the mouse through the real input, one test for each row, named by the row: what Kieron does and what he should see, with
/// the message line's exact text. The rules (what a click may do, the board's two leads) are the core suites'; this shows that the mouse reaches them in the game.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CableToolScenarioTest
{
    private const string PowerMustBeOff = "the power must be off";
    private const string NoCableHere = "no cable goes here";
    private const int DrivesOfTheFirstJob = 2;
    // Chosen, not derived: the two views of row A3 (turn, tilt in degrees, zoom steps): from above and close, and from a side.
    private static readonly (double Turn, double Tilt, int Zoom)[] AboveAndSide = [(0, 50, 2), (60, 25, 1)];
    private static readonly string[] CableIds = ["p8", "p9", "drive-power", "floppy-ribbon", "disk-ribbon"];

    private static Cable CableById(ISceneRunner runner, string id) => BenchOf(runner).Shop.Machine.Chassis.Cables.Single(cable => cable.Id == id);

    private static string Message(ISceneRunner runner) => HudOf(runner).Message.Current;

    private static bool IsOut(ISceneRunner runner, string id) => !CableById(runner, id).Plugs.Any(plug => plug.IsPluggedIn);

    private static bool IsIn(ISceneRunner runner, string id) => CableById(runner, id).IsPluggedAtEveryEnd;

    private static async Task Start(ISceneRunner runner, bool tool = true)
    {
        await CablesShown(runner);
        if (tool)
        {
            await ChooseCable(runner);
        }
    }

    private static async Task Remove(ISceneRunner runner, string id)
    {
        await ClickCable(runner, CableById(runner, id));
        AssertThat(IsOut(runner, id)).OverrideFailureMessage($"{id} was not removed by the click; message: '{Message(runner)}'").IsTrue();
    }

    // The empty connector a click brings the cable back at: where the cable's last plug belongs, or its first.
    private static Connector HomeOf(ISceneRunner runner, string id, int plug) => CableById(runner, id).Plugs[plug].Home!;

    private static async Task AssertLaidClean(ISceneRunner runner, string step)
    {
        await Settled(runner);
        var view = ViewOf(runner);
        AssertThat(view.Unrouted.Count).OverrideFailureMessage($"{step}: unrouted: " + string.Join("; ", view.Unrouted.Select(entry => $"{entry.Key}: {entry.Value}"))).IsEqual(0);
        var report = CableCheck.Evaluate([.. view.Laid.Values], view.Space.PartBoxes(), view.Space.Bounds());
        AssertThat(report.IsClean).OverrideFailureMessage($"{step}: the cables do not check clean: {report}").IsTrue();
    }

    private static async Task PowerOnWorking(ISceneRunner runner)
    {
        await StartAt.CardSwapped(runner);
        await StartAt.PoweredOn(runner);
    }

    private static async Task WaitForPrompt(ISceneRunner runner)
    {
        var bench = BenchOf(runner);
        var post = bench.Shop.Data.Post;
        await Wait.Until(runner, () => bench.MonitorDisplay.Text.EndsWith(post.Prompt, System.StringComparison.Ordinal), TestTimings.Beyond(post.CountSeconds + ((post.Lines.Count + 1) * post.LineSeconds)), "the prompt");
    }

    // A

    [TestCase]
    public async Task A1_the_five_cables_are_drawn_plugged_in_at_every_end_and_the_line_is_empty()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        AssertThat(BenchOf(runner).Shop.Machine.Chassis.Cables.Select(cable => cable.Id).OrderBy(id => id).ToArray()).IsEqual(CableIds.OrderBy(id => id).ToArray());
        foreach (var id in CableIds)
        {
            AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} is not plugged in at every end").IsTrue();
            AssertThat(ViewOf(runner).Nodes.ContainsKey(id)).OverrideFailureMessage($"{id} is not drawn").IsTrue();
        }

        await AssertLaidClean(runner, "all in");
        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task A2_hovering_a_cable_names_it_by_its_label()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        foreach (var id in CableIds)
        {
            var cable = CableById(runner, id);
            var at = await ShowFrom(runner, () => PointOnCable(runner, cable)) ?? throw new System.InvalidOperationException($"no view shows {id}");
            PickerOf(runner).PickAt(at, out var label);
            AssertThat(label).OverrideFailureMessage($"the label at {id}").IsEqual(cable.Name);
        }
    }

    [TestCase]
    public async Task A3_from_above_and_from_the_side_both_ribbons_are_drawn_and_the_line_is_empty()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        foreach (var (turn, tilt, zoom) in AboveAndSide)
        {
            await FrameHelpers.LookFrom(runner, turn, tilt, zoom);
            foreach (var id in new[] { "disk-ribbon", "floppy-ribbon" })
            {
                AssertThat(ViewOf(runner).Nodes.TryGetValue(id, out var node) && MeshesOf(node).Any(mesh => mesh.IsVisibleInTree()))
                    .OverrideFailureMessage($"{id} is not drawn at turn {turn}, tilt {tilt}").IsTrue();
            }

            AssertThat(Message(runner)).IsEqual(string.Empty);
            await FrameHelpers.LookBack(runner, turn, tilt, zoom);
        }
    }

    // B

    [TestCase]
    public async Task B0_a_click_with_the_hand_or_the_screwdriver_does_nothing_to_a_cable()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner, tool: false);

        foreach (var choose in new[] { ChooseHand, ChooseScrewdriver })
        {
            await choose(runner);
            foreach (var id in CableIds)
            {
                await ClickCable(runner, CableById(runner, id));
                AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} was touched").IsTrue();
            }
        }

        AssertThat(Message(runner)).IsEqual(string.Empty);
        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("the hand view opened on a cable").IsFalse();
    }

    [TestCase]
    public async Task B1_the_cable_tool_removes_p8_whole_and_its_board_block_shows_a_mark()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        await Remove(runner, "p8");

        AssertThat(CableById(runner, "p8").Plugs.Any(plug => plug.IsPluggedIn)).OverrideFailureMessage("a plug of p8 is still in, the supply end too").IsFalse();
        AssertThat(ViewOf(runner).Nodes.ContainsKey("p8")).OverrideFailureMessage("p8 is still drawn").IsFalse();
        AssertThat(ViewOf(runner).Marks.ContainsKey(HomeOf(runner, "p8", 1))).OverrideFailureMessage("its board block shows no mark").IsTrue();
        AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage("the removing click opened the hand view").IsFalse();
        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    // Playtest, 22 Dec 2026: removing the cable under the pointer left the outline reading a node that was out of the scene, and the engine logged an error every time.
    [TestCase]
    public async Task B1_removing_the_cable_under_the_pointer_raises_no_engine_error()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        using var errors = EngineErrors.Watch();

        await Remove(runner, "p8");
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(errors.Seen.ToArray()).IsEmpty();
    }

    [TestCase]
    public async Task B2_every_other_cable_goes_whole_when_clicked_and_none_is_left_in_the_air()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        foreach (var id in CableIds.Skip(1))
        {
            await Remove(runner, id);
            AssertThat(ViewOf(runner).Nodes.ContainsKey(id)).OverrideFailureMessage($"{id} is still drawn").IsFalse();
        }

        AssertThat(IsIn(runner, "p8")).IsTrue();
        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task B3_with_the_power_on_the_click_is_refused_and_the_cable_stays()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        await PowerOnWorking(runner);

        await ClickCable(runner, CableById(runner, "p9"));

        AssertThat(IsIn(runner, "p9")).IsTrue();
        AssertThat(Message(runner)).IsEqual(PowerMustBeOff);
    }

    [TestCase]
    public async Task B4_the_cable_tool_on_a_screw_the_board_or_empty_space_changes_no_cable_and_nothing_else()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        var screwsBefore = BenchOf(runner).Shop.Machine.Chassis.Screws.Select(screw => screw.IsOut).ToList();
        var screw = Screws(runner).First();

        var at = await ShowScrew(runner, screw);
        if (at is { } point)
        {
            await ClickAt(runner, point);
        }

        await ClickAt(runner, BenchPoints.EmptyBench);

        foreach (var id in CableIds)
        {
            AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} changed").IsTrue();
        }

        AssertThat(BenchOf(runner).Shop.Machine.Chassis.Screws.Select(s => s.IsOut).ToList()).OverrideFailureMessage("a screw changed").IsEqual(screwsBefore);
        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task B4_the_cable_tool_dragging_a_card_moves_nothing_and_says_nothing()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        await CablesShown(runner);
        await StartAt.BracketScrewOut(runner);
        var from = await CardHelpers.ShowCard(runner, bench.SlotCard) ?? throw new System.InvalidOperationException("the card cannot be seen");
        await ChooseCable(runner);

        await CardHelpers.DragCard(runner, from, CardHelpers.BinPoint(runner));

        AssertThat(bench.Shop.Machine.SlotState()).IsEqual(SlotState.Seated);
        AssertThat(bench.SlotCard.Visible).IsTrue();
        AssertThat(bench.CarriedCard.Visible).IsFalse();
        foreach (var id in CableIds)
        {
            AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} changed").IsTrue();
        }

        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task B4_the_cable_tool_dragging_the_cover_moves_nothing_and_says_nothing()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await runner.SimulateFrames(TestFrames.CaptureFrames);
        var cover = CoverHelpers.CoverOf(runner);
        await TurnBy(runner, SideTurnDegrees);
        var at = await ShowScrew(runner, cover.Cover) ?? throw new System.InvalidOperationException("the cover cannot be seen");
        await TakeScrewsOut(runner);
        await ChooseCable(runner);

        await CoverHelpers.DragCover(runner, at, CoverHelpers.PastTheEnd(cover));
        await runner.SimulateFrames(TestFrames.SettleFrames);

        AssertThat(cover.State.IsClosed).IsTrue();
        AssertThat(cover.State.Position).IsEqual(0.0);
        AssertThat(cover.Dragging).IsFalse();
        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    // C

    [TestCase]
    public async Task C1_and_C2_a_click_on_the_empty_p8_and_p9_blocks_brings_each_back_plugged_in_at_both_ends_and_laid_clean()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        foreach (var id in new[] { "p8", "p9" })
        {
            var home = HomeOf(runner, id, 1);
            await Remove(runner, id);
            AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage($"removing {id} opened the hand view").IsFalse();
            await ClickConnector(runner, home);
            AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} did not come back: '{Message(runner)}'").IsTrue();
            AssertThat(HandViewOf(runner).IsOpen).OverrideFailureMessage($"adding {id} opened the hand view").IsFalse();
            AssertThat(Message(runner)).IsEqual(string.Empty);
            await AssertLaidClean(runner, $"{id} back");
        }
    }

    [TestCase]
    public async Task C3_and_C4_the_hard_disk_s_Molex_or_the_floppy_s_Berg_connector_brings_back_the_one_drive_lead()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        var lead = CableById(runner, "drive-power");
        var cables = BenchOf(runner).Shop.Machine.Chassis.Cables.Count;

        foreach (var plug in new[] { lead.Plugs[1], lead.Plugs[^1] })
        {
            await Remove(runner, "drive-power");
            await ClickConnector(runner, plug.Home!);
            AssertThat(IsIn(runner, "drive-power")).OverrideFailureMessage($"the lead did not come back from the {plug.Kind} connector: '{Message(runner)}'").IsTrue();
            AssertThat(BenchOf(runner).Shop.Machine.Chassis.Cables.Count).OverrideFailureMessage("a second cable appeared").IsEqual(cables);
            AssertThat(Message(runner)).IsEqual(string.Empty);
            await AssertLaidClean(runner, $"lead back from {plug.Kind}");
        }
    }

    [TestCase]
    public async Task C5_either_end_of_a_ribbon_brings_the_whole_ribbon_back()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        foreach (var id in new[] { "disk-ribbon", "floppy-ribbon" })
        {
            foreach (var plug in CableById(runner, id).Plugs.ToList())
            {
                await Remove(runner, id);
                await ClickConnector(runner, plug.Home!);
                AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} did not come back from its connector {plug.Home!.Id}: '{Message(runner)}'").IsTrue();
                await AssertLaidClean(runner, $"{id} back");
            }
        }
    }

    [TestCase]
    public async Task C6_the_supply_s_spare_outlet_brings_nothing_and_says_so()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        var belonging = BenchOf(runner).Shop.Machine.Chassis.Cables.SelectMany(cable => cable.Plugs).Select(plug => plug.Home).ToHashSet();
        var spare = BenchOf(runner).Shop.Machine.Chassis.PowerSupply!.Connectors.First(connector => !connector.IsPluggedIn && !belonging.Contains(connector));

        await ClickConnector(runner, spare);

        foreach (var id in CableIds)
        {
            AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} changed").IsTrue();
        }

        AssertThat(Message(runner)).IsEqual(NoCableHere);
    }

    [TestCase]
    public async Task C7_a_click_on_the_board_or_on_empty_space_changes_nothing()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        await Remove(runner, "p9");

        await ClickAt(runner, BenchPoints.EmptyBench);

        AssertThat(IsOut(runner, "p9")).OverrideFailureMessage("the click on empty space brought p9 back").IsTrue();
        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task C8_with_the_power_on_a_click_on_an_empty_connector_is_refused()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        var home = HomeOf(runner, "p9", 1);
        await Remove(runner, "p9");
        await PowerOnWorking(runner);

        await ClickConnector(runner, home);

        AssertThat(IsOut(runner, "p9")).OverrideFailureMessage("p9 came back with the power on").IsTrue();
        AssertThat(Message(runner)).IsEqual(PowerMustBeOff);
    }

    // D

    [TestCase]
    public async Task D1_and_D2_with_p8_or_p9_out_the_monitor_is_black_nothing_beeps_and_the_supply_fan_runs()
    {
        foreach (var lead in new[] { "p8", "p9" })
        {
            using var level = CableLevel.On();
            using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
            await Start(runner);
            await StartAt.CardSwapped(runner);
            await Remove(runner, lead);

            await StartAt.PoweredOn(runner);
            var bench = BenchOf(runner);
            await Wait.ForGameSeconds(runner, bench.Shop.Data.Post.CountSeconds, "the time a POST count would take");

            AssertThat(bench.MonitorDisplay.Text).OverrideFailureMessage($"{lead} out: the monitor shows text").IsEqual(string.Empty);
            AssertThat(bench.Sound.Log.Entries.Count).OverrideFailureMessage($"{lead} out: something sounded").IsEqual(0);
            AssertThat(bench.Sound.Fan.Playing).OverrideFailureMessage($"{lead} out: the fan is not running").IsTrue();
            AssertThat(Message(runner)).IsEqual(string.Empty);
        }
    }

    [TestCase]
    public async Task D3_with_both_leads_in_the_first_job_s_dead_card_beeps_its_video_fault()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        await StartAt.PoweredOn(runner);

        var bench = BenchOf(runner);
        AssertThat(bench.Sound.Log.Entries.Count).IsEqual(1);
        AssertThat(bench.Sound.Log.Entries[0].Cue).IsEqual(bench.Shop.Data.CueFor(BeepKind.VideoFault));
        AssertThat(Message(runner)).IsEqual(string.Empty);
    }

    [TestCase]
    public async Task D4_with_both_ribbons_removed_the_monitor_says_each_drive_is_not_found_and_the_machine_starts()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        await StartAt.CardSwapped(runner);
        await Remove(runner, "disk-ribbon");
        await Remove(runner, "floppy-ribbon");

        await StartAt.PoweredOn(runner);
        await WaitForPrompt(runner);

        var text = BenchOf(runner).MonitorDisplay.Text;
        AssertThat(text.Contains("Fixed disk 0 ... not found", System.StringComparison.Ordinal)).OverrideFailureMessage(text).IsTrue();
        AssertThat(text.Contains("Floppy drive 0 ... not found", System.StringComparison.Ordinal)).OverrideFailureMessage(text).IsTrue();
    }

    [TestCase]
    public async Task D5_with_the_drive_lead_removed_both_drives_are_not_found_and_the_machine_starts()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        await StartAt.CardSwapped(runner);
        await Remove(runner, "drive-power");

        await StartAt.PoweredOn(runner);
        await WaitForPrompt(runner);

        var text = BenchOf(runner).MonitorDisplay.Text;
        AssertThat(text.Split('\n').Count(line => line.Contains("not found", System.StringComparison.Ordinal))).OverrideFailureMessage(text).IsEqual(DrivesOfTheFirstJob);
    }

    [TestCase]
    public async Task D6_with_everything_put_back_the_machine_boots_normally()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        await StartAt.CardSwapped(runner);
        foreach (var id in CableIds)
        {
            var home = HomeOf(runner, id, 1);
            await Remove(runner, id);
            await ClickConnector(runner, home);
            AssertThat(IsIn(runner, id)).OverrideFailureMessage($"{id} did not come back: '{Message(runner)}'").IsTrue();
        }

        await StartAt.PoweredOn(runner);
        await WaitForPrompt(runner);

        var bench = BenchOf(runner);
        AssertThat(bench.MonitorDisplay.Text.Contains("not found", System.StringComparison.Ordinal)).OverrideFailureMessage(bench.MonitorDisplay.Text).IsFalse();
        AssertThat(bench.Sound.Log.Entries[0].Cue).IsEqual(bench.Shop.Data.CueFor(BeepKind.GoodBoot));
    }

    [TestCase]
    public async Task D7_a_job_that_starts_with_the_drive_lead_removed_shows_its_marks_and_the_tool_brings_it_back()
    {
        using var level = CableLevel.On();
        using var job = ShopDataPath.Use(ShopDataPath.CableMissingJob);
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);

        AssertThat(IsOut(runner, "drive-power")).OverrideFailureMessage("the lead arrived plugged in").IsTrue();
        AssertThat(ViewOf(runner).Nodes.ContainsKey("drive-power")).OverrideFailureMessage("the missing lead is drawn").IsFalse();
        var lead = CableById(runner, "drive-power");
        AssertThat(lead.Plugs.Skip(1).All(plug => ViewOf(runner).Marks.ContainsKey(plug.Home!))).OverrideFailureMessage("a drive's lead connector shows no mark").IsTrue();

        await ClickConnector(runner, lead.Plugs[1].Home!);

        AssertThat(IsIn(runner, "drive-power")).OverrideFailureMessage($"the lead did not come back: '{Message(runner)}'").IsTrue();
        await AssertLaidClean(runner, "lead put back");
    }

    // G

    [TestCase]
    public async Task G1_dragging_the_drive_cage_out_with_a_cabled_drive_in_it_is_refused_until_its_cables_are_removed()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        var bench = BenchOf(runner);
        var chassis = bench.Shop.Machine.Chassis;
        var cage = new Place("drive-5.25", "slot.bay_525_upper");
        await CablesShown(runner);
        await StartAt.DriveScrewsOut(runner, cage);
        var body = Nodes.Find<Node3D>(bench.Assembly.Drives.Single(drive => drive.Place == cage).Node, "drive_cage");
        var from = await ShowPart(runner, body) ?? throw new System.InvalidOperationException("the cage cannot be seen");

        var before = Routes(runner);
        var homes = CableIds.ToDictionary(id => id, id => HomeOf(runner, id, 1));
        var taken = chassis.PartAt(cage)!;

        await CardHelpers.LiftCard(runner, from);

        AssertThat(Message(runner)).IsEqual("unplug its cables first");
        await CardHelpers.Release(runner);
        AssertThat(chassis.PartAt(cage)).IsNotNull();

        await ChooseCable(runner);
        await Remove(runner, "drive-power");
        await Remove(runner, "disk-ribbon");
        await ChooseHand(runner);
        await CardHelpers.ShowWholeBench(runner);
        var again = await ShowPart(runner, body) ?? throw new System.InvalidOperationException("the cage cannot be seen");
        await CardHelpers.DragCard(runner, again, CardHelpers.BoxPoint(runner));

        AssertThat(chassis.PartAt(cage)).OverrideFailureMessage($"the cage stayed in: '{Message(runner)}'").IsNull();
        await AssertLaidClean(runner, "cage out");

        // the same parts again give the same layout
        if (HandViewOf(runner).IsOpen)
        {
            await CardHelpers.PutDownHeldPart(runner);
        }

        await ChooseHand(runner);
        await CardHelpers.DragBoxPartTo(runner, 0, "drive_cage", CardHelpers.OnSlotPlaneOver(runner, "slot.bay_525_upper"));
        AssertThat(chassis.PartAt(cage)).OverrideFailureMessage($"the cage did not go back: '{Message(runner)}'").IsSame(taken);
        await ChooseCable(runner);
        await ClickConnector(runner, homes["drive-power"]);
        await ClickConnector(runner, homes["disk-ribbon"]);
        await Settled(runner);
        AssertThat(Routes(runner)).OverrideFailureMessage("the layout with the cage back is not the one it had").IsEqual(before);
    }

    // Kieron, 22 Dec 2026: "the cable layout stable and never random". Every route of the machine as text, so that two layouts compare.
    private static string[] Routes(ISceneRunner runner) => [.. ViewOf(runner).Laid.OrderBy(entry => entry.Key).Select(entry => $"{entry.Key} {string.Join(' ', entry.Value.Path)}")];

    [TestCase]
    public async Task S1_removing_and_adding_cables_by_mouse_in_any_order_leaves_every_cable_where_it_was()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        var before = Routes(runner);
        var homes = CableIds.ToDictionary(id => id, id => HomeOf(runner, id, 1));

        foreach (var id in CableIds)
        {
            await Remove(runner, id);
            await ClickConnector(runner, homes[id]);
            await Settled(runner);
            AssertThat(Routes(runner)).OverrideFailureMessage($"a cable moved when {id} was removed and added again").IsEqual(before);
        }

        foreach (var id in CableIds)
        {
            await Remove(runner, id);
        }

        foreach (var id in CableIds.Reverse())
        {
            await ClickConnector(runner, homes[id]);
        }

        await Settled(runner);
        AssertThat(Routes(runner)).OverrideFailureMessage("a cable moved when all were removed and added again in the other order").IsEqual(before);
    }

    [TestCase]
    public async Task S2_cables_laid_while_the_job_is_still_offered_go_round_the_parts()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(GameScene, TestClock.Fast);
        await Settled(runner);
        await AcceptJob(runner);
        await CablesShown(runner);

        await AssertLaidClean(runner, "laid before the job was accepted");
    }

    // E

    [TestCase]
    public async Task E2_the_two_drive_connectors_bring_back_the_same_one_lead_never_a_second_cable()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await Start(runner);
        var lead = CableById(runner, "drive-power");
        var cables = BenchOf(runner).Shop.Machine.Chassis.Cables.Count;
        await Remove(runner, "drive-power");

        await ClickConnector(runner, lead.Plugs[1].Home!);
        await ClickConnector(runner, lead.Plugs[^1].Home!);

        AssertThat(BenchOf(runner).Shop.Machine.Chassis.Cables.Count).IsEqual(cables);
        AssertThat(lead.Plugs.All(plug => plug.IsPluggedIn)).IsTrue();
        AssertThat(lead.Plugs[1].Kind).IsNotEqual(lead.Plugs[^1].Kind);
    }
}
