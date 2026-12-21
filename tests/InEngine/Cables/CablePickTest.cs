using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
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
    public async Task A_click_a_few_pixels_off_a_thin_lead_still_names_the_cable_and_hover_names_it_by_label()
    {
        using var level = CableLevel.On();
        using var runner = SceneRunners.Load(MainScene, TestClock.Fast);
        await CablesShown(runner);
        var view = ViewOf(runner);
        var picker = PickerOf(runner);
        var cable = BenchOf(runner).Shop.Machine.Chassis.Cables.First(candidate => candidate.Id == "floppy-ribbon");
        var plug = cable.Plugs[0];
        var at = await ShowFrom(runner, () => PointOnPlug(runner, plug)) ?? throw new System.InvalidOperationException("no view shows the plug");

        var named = picker.PickAt(at + new Vector2(NearMiss, 0), out var label) ?? picker.PickAt(at + new Vector2(-NearMiss, 0), out label);

        AssertThat(named is not null && view.CableOf(named) == cable).OverrideFailureMessage("a click beside the cable did not name it").IsTrue();
        AssertThat(label).IsEqual(cable.Name);
    }
}
