using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>The cable check (change 0038, AC8 in core): each fault it is built to find, a clean layout clean, and the first job's machine and the stress machine clean.</summary>
public class CableCheckTests
{
    private static readonly Aabb Case = new(Vector3.Zero, new Vector3(0.5f, 0.2f, 0.4f));
    private static readonly IReadOnlyList<Aabb> NoParts = [];

    private const float Radius = 0.003f;
    private const int SamplesPerLine = 40;

    // Beside each other with a gap: the centres are this far apart, a little over two radii.
    private const float PairSpacing = 0.010f;
    private const float RadiiPerPair = 2f;

    // How exact the gap and the length are to the sample.
    private const float Tolerance = 0.0001f;

    // The test's run: along the case's length, from Start, this far; and a second run that leaves it sideways.
    private const float RunSpan = 0.3f;
    private const float SideRun = 0.2f;

    // The middle of a run, and how far a crossing cable reaches each side of it.
    private const float MidShare = 0.5f;
    private const float CrossReach = 0.1f;

    // A part: a cube on the run, with a plug that goes this far into it.
    private const float PartEdge = 0.1f;
    private const float PlugDepth = 0.01f;

    private static readonly Vector3 Start = new(0.1f, 0.1f, 0.1f);
    private static readonly Vector3 Far = Start + (Vector3.Right * RunSpan);
    private static readonly Vector3 Middle = Start.Lerp(Far, MidShare);

    private static LaidCable Line(Vector3 from, Vector3 to) =>
        new(Enumerable.Range(0, SamplesPerLine + 1).Select(i => from.Lerp(to, i / (float)SamplesPerLine)).ToList(), Radius);

    private static LaidCable Crossing() => Line(Middle + (Vector3.Forward * CrossReach), Middle + (Vector3.Back * CrossReach));

    [Fact]
    public void Two_cables_that_cross_are_counted_as_overlapping()
    {
        var report = CableCheck.Evaluate([Line(Start, Far), Crossing()], NoParts, Case);
        Assert.True(report.CableOverlaps > 0);
        Assert.True(report.MinCableGap < 0);
        Assert.False(report.IsClean);
    }

    [Fact]
    public void Parallel_cables_with_a_gap_are_clean_and_the_gap_is_reported()
    {
        var beside = Line(Start + (Vector3.Back * PairSpacing), Far + (Vector3.Back * PairSpacing));
        var report = CableCheck.Evaluate([Line(Start, Far), beside], NoParts, Case);
        Assert.True(report.IsClean);
        Assert.Equal(PairSpacing - (RadiiPerPair * Radius), report.MinCableGap, Tolerance);
    }

    [Fact]
    public void Cables_leaving_by_one_hole_may_touch_there()
    {
        var apart = Line(Start, Far + (Vector3.Back * SideRun));
        Assert.Equal(0, CableCheck.Evaluate([Line(Start, Far), apart], NoParts, Case).CableOverlaps);
    }

    [Fact]
    public void A_cable_through_a_part_is_counted_but_its_own_plug_end_is_not()
    {
        var part = new Aabb(Middle - (Vector3.One * PartEdge * MidShare), Vector3.One * PartEdge);
        Assert.True(CableCheck.Evaluate([Line(Start, Far)], [part], Case).PartHits > 0);
        var plugsIn = Line(Start, new Vector3(part.Position.X + PlugDepth, Start.Y, Start.Z));
        Assert.Equal(0, CableCheck.Evaluate([plugsIn], [part], Case).PartHits);
    }

    [Fact]
    public void A_cable_outside_the_case_is_counted()
    {
        var outside = Line(Start, Far + (Vector3.Right * Case.Size.X));
        Assert.True(CableCheck.Evaluate([outside], NoParts, Case).OutOfBounds > 0);
    }

    [Fact]
    public void Lengths_are_reported_per_cable_and_a_lone_cable_has_no_gap()
    {
        var report = CableCheck.Evaluate([Line(Start, Far)], NoParts, Case);
        Assert.Equal(RunSpan, report.Lengths.Single(), Tolerance);
        Assert.True(float.IsPositiveInfinity(report.MinCableGap));
        Assert.Equal("", report.Worst);
    }

    [Fact]
    public void The_report_says_what_it_found_in_words()
    {
        var text = CableCheck.Evaluate([Line(Start, Far), Crossing()], NoParts, Case).ToString();
        Assert.Contains("overlaps", text);
        Assert.Contains("worst cables 0 and 1", text);
    }

    [Fact]
    public void A_straight_line_has_no_turn_and_a_right_angle_is_over_the_limit()
    {
        Assert.Equal(0, CableCheck.SharpestTurnDegrees(Line(Start, Far).Path));
        Assert.Equal(0, CableCheck.SharpestTurnDegrees([Start]));
        var corner = new List<Vector3> { Start, Far, Far + (Vector3.Back * SideRun) };
        Assert.True(CableCheck.SharpestTurnDegrees(corner) > CableCheck.TurnLimitDegrees);
    }

    [Theory]
    [InlineData("first-job")]
    [InlineData("stress")]
    public void The_machine_is_checked_clean_with_every_cable_laid_one_after_another(string scenario)
    {
        var world = RouterWorld.Load(scenario);
        var router = new GridRouter();
        var laid = new List<LaidCable>();
        foreach (var wire in world.Cables)
        {
            var result = router.Route(world.Request(wire, laid));
            Assert.True(result.Found, $"{wire.Name}: {result.Reason}");
            laid.Add(new LaidCable(result.Path!, wire.Radius));
            var report = CableCheck.Evaluate(laid, world.Parts, world.Bounds);
            Assert.True(report.IsClean, $"after '{wire.Name}': {report}");
        }

        Assert.Equal(world.Cables.Count, laid.Count);
    }
}
