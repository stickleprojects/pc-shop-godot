using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using PcShop.Domain.Cables;
using PcShop.Game.Cables;
using PcShop.Tests.Support;
using static GdUnit4.Assertions;
using static PcShop.Tests.Support.BenchHelpers;
using static PcShop.Tests.Support.CableHelpers;

namespace PcShop.Tests.Cables;

/// <summary>
/// Change 0038, M3 (AC4): the cables never take the parts' pick area away. The frame is sampled on a grid; every part the picker names without the cables is still named, in a set share of those samples, with them (the cables
/// are thin: the board, the supply and the drives keep nearly all of theirs), and a click on a thin lead a few pixels off its line still names the cable.
/// </summary>
[TestSuite]
[RequireGodotRuntime]
public class CablePickTest
{
    // Chosen, not derived: the grid of samples over the frame, in pixels between samples.
    private const int Step = 8;

    // Chosen, not derived: the least share of a part's samples that must still name it with the cables laid: the spike's board kept 77 to 91 per cent, and the narrow ISA socket row, which a ribbon crosses, 61 per cent at its worst
    // view (the first job's cables, 22 Dec 2026); half leaves room for a lead over a small piece, while a cable that swallowed a part would fall far below it.
    private const double LeastKept = 0.5;

    // Chosen, not derived: the fewest samples a part needs to be judged by (a part seen by fewer than this in a view says nothing).
    private const int FewestSamples = 20;

    // How far, in pixels, off a thin lead's line a click still names the cable: the pick proxy is wider than the lead.
    private const int NearMiss = 2;

    // Chosen, not derived: the views sampled (turn, tilt in degrees, zoom steps): the start view, from above and close, and from a side.
    private static readonly (double Turn, double Tilt, int Zoom)[] Looks = [(0, 0, 0), (0, 50, 2), (60, 25, 1)];

    private static Dictionary<Node3D, int> Counts(ISceneRunner runner)
    {
        var picker = PickerOf(runner);
        var counts = new Dictionary<Node3D, int>();
        for (var x = 0; x < TestFrames.Width; x += Step)
        {
            for (var y = 0; y < TestFrames.Height; y += Step)
            {
                if (picker.PickAt(new Vector2(x, y), out _) is { } part)
                {
                    counts[part] = counts.GetValueOrDefault(part) + 1;
                }
            }
        }

        return counts;
    }

    [TestCase]
    public async Task With_the_cables_laid_every_part_keeps_a_set_share_of_its_pick_area()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var view = ViewOf(runner);
        var judged = 0;
        foreach (var (turn, tilt, zoom) in Looks)
        {
            await FrameHelpers.LookFrom(runner, turn, tilt, zoom);
            view.Root.Visible = false;
            var without = Counts(runner);
            view.Root.Visible = true;
            var with = Counts(runner);
            foreach (var (part, count) in without.Where(entry => entry.Value >= FewestSamples && !view.Nodes.Values.Contains(entry.Key)))
            {
                judged++;
                var kept = with.GetValueOrDefault(part);
                AssertThat((double)kept / count).OverrideFailureMessage($"{part.Name} keeps {kept} of {count} samples at turn {turn}, tilt {tilt}, zoom {zoom}").IsGreaterEqual(LeastKept);
            }

            await FrameHelpers.LookBack(runner, turn, tilt, zoom);
        }

        AssertThat(judged).OverrideFailureMessage("no part had enough samples to be judged").IsGreater(0);
    }

    [TestCase]
    public async Task A_click_a_few_pixels_off_a_thin_lead_names_the_cable_by_label_and_removes_it_whole()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        await ChooseCable(runner);
        var view = ViewOf(runner);
        var cable = CableById(runner, "drive-power");
        var on = await ShowFrom(runner, () => PointOnCable(runner, cable)) ?? throw new System.InvalidOperationException("no view shows the cable");
        var at = on + new Vector2(NearMiss, 0);
        if (CableAt(runner, at) is null)
        {
            at = on - new Vector2(NearMiss, 0);
        }

        await Hover(runner, at);
        AssertThat(CableAt(runner, at) == cable).OverrideFailureMessage("a click beside the cable did not name it").IsTrue();
        AssertThat(ShownLabel(runner)).IsEqual(cable.Name);

        await ClickAt(runner, at);

        AssertThat(cable.Plugs.Any(plug => plug.IsPluggedIn)).OverrideFailureMessage("the click beside the cable did not remove it whole").IsFalse();
        AssertThat(view.Nodes.ContainsKey(cable.Id)).OverrideFailureMessage("the removed cable is still drawn").IsFalse();
    }

    // AC7 (Kieron, 21 Dec 2026): P8 and P9 look alike and lie side by side, so landing on either counts, as long as the label names the one picked and the click removes that one.
    [TestCase]
    public async Task Hovering_P8_or_P9_labels_one_of_the_two_and_the_click_removes_the_one_the_label_names()
    {
        foreach (var aim in new[] { "p8", "p9" })
        {
            using var level = CableLevel.On();
            using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
            await CablesShown(runner);
            await ChooseCable(runner);
            var pair = new[] { CableById(runner, "p8"), CableById(runner, "p9") };
            var aimed = CableById(runner, aim);
            var at = await ShowFrom(runner, () => PointOnCable(runner, aimed)) ?? throw new System.InvalidOperationException($"no view shows the cable {aim}");

            await Hover(runner, at);
            var label = ShownLabel(runner);
            var named = pair.SingleOrDefault(candidate => candidate.Name == label);
            AssertThat(named).OverrideFailureMessage($"hovering {aim} showed the label '{label}'").IsNotNull();
            AssertThat(CableAt(runner, at) == named).OverrideFailureMessage($"hovering {aim}: the label names {label}, the picker another cable").IsTrue();

            await ClickAt(runner, at);

            AssertThat(named!.Plugs.Any(plug => plug.IsPluggedIn)).OverrideFailureMessage($"aiming at {aim}: {named.Id}, the one the label named, was not removed").IsFalse();
            var other = pair.Single(candidate => candidate != named);
            AssertThat(other.IsPluggedAtEveryEnd).OverrideFailureMessage($"aiming at {aim}: {other.Id} was removed too").IsTrue();
        }
    }

    private static Cable CableById(ISceneRunner runner, string id) => BenchOf(runner).Shop.Machine.Chassis.Cables.Single(cable => cable.Id == id);

    private static Cable? CableAt(ISceneRunner runner, Vector2 at) => PickerOf(runner).PickAt(at, out _) is { } node ? ViewOf(runner).CableOf(node) : null;
}
