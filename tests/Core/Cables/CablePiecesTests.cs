using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>
/// Change 0038, Kieron's playtest of 21 Dec 2026: the cables as drawn. A lead is drawn along its route, never across a corner of it (the lead went through the hard disk); a ribbon bends only across its
/// thickness, with its width along the axis of the bend, and twists between bends, never turning flat on its face (the "impossible shapes" at right angles).
/// </summary>
public class CablePiecesTests
{
    // Chosen, not derived: how far a drawn lead may stray from the route, in metres (the router keeps 2 mm clear of a part beyond the lead's radius).
    private const float StrayLimit = 0.002f;

    // Chosen, not derived: how far from a whole axis the across of a piece may be at a bend, in the dot product with the axis (cos of about 18 degrees).
    private const float AlongBendAxis = 0.95f;

    // Chosen, not derived: the most two neighbouring pieces' widths may turn between them, in degrees: a gentle twist, not a jump.
    private const float TwistLimitDegrees = 50f;

    // Chosen, not derived: the least a run's direction must change, in degrees, to be a bend.
    private const float BendDegrees = 10f;

    // Chosen, not derived: the spacing of the samples of a test route, as the router's own.
    private const float Spacing = 0.006f;

    // Chosen, not derived: how far from a right angle a width may be to its piece, in the dot product.
    private const float RightAngleTolerance = 0.01f;

    // Chosen, not derived: the length of a run and the height of a climb in the test routes, in metres (a hand's breadth of ribbon and a few fingers).
    private const float Run = 0.2f;
    private const float Climb = 0.1f;
    private static readonly Vector3 Along = new(Run, 0, 0);
    private static readonly Vector3 Sideways = new(Run, 0, Run);
    private static readonly Vector3 Up = new(Run, Climb, 0);
    private static readonly Vector3 UpAndAcross = new(Run, Climb, Run);

    internal static List<Vector3> Polyline(params Vector3[] corners)
    {
        var path = new List<Vector3> { corners[0] };
        foreach (var corner in corners.Skip(1))
        {
            var from = path[^1];
            var steps = Math.Max(1, Mathf.CeilToInt(from.DistanceTo(corner) / Spacing));
            path.AddRange(Enumerable.Range(1, steps).Select(step => from.Lerp(corner, step / (float)steps)));
        }

        return path;
    }

    internal static float DistanceToPieces(Vector3 point, IReadOnlyList<CablePiece> pieces) =>
        pieces.Min(piece => point.DistanceTo(ClosestOn(piece, point)));

    private static Vector3 ClosestOn(CablePiece piece, Vector3 point)
    {
        var along = piece.To - piece.From;
        return piece.From + (along * Math.Clamp((point - piece.From).Dot(along) / along.LengthSquared(), 0f, 1f));
    }

    // The rules of a ribbon as drawn: each width is at right angles to its piece, a bend is across a width that lies along the axis of the bend, and neighbours twist gently.
    internal static void AssertRibbonKeepsItsFolds(IReadOnlyList<CablePiece> pieces, string what)
    {
        Assert.NotEmpty(pieces);
        foreach (var piece in pieces)
        {
            Assert.True(Math.Abs((piece.To - piece.From).Normalized().Dot(piece.Across)) < RightAngleTolerance, $"{what}: a width is not at right angles to its piece");
        }

        for (var index = 1; index < pieces.Count; index++)
        {
            var before = (pieces[index - 1].To - pieces[index - 1].From).Normalized();
            var after = (pieces[index].To - pieces[index].From).Normalized();
            var turn = Mathf.RadToDeg(before.AngleTo(after));
            var across = Mathf.RadToDeg(Math.Min(pieces[index - 1].Across.AngleTo(pieces[index].Across), pieces[index - 1].Across.AngleTo(-pieces[index].Across)));
            Assert.True(across <= TwistLimitDegrees, $"{what}: pieces {index - 1} and {index} twist {across:0} degrees");
            if (turn > BendDegrees)
            {
                var axis = before.Cross(after).Normalized();
                Assert.True(Math.Abs(axis.Dot(pieces[index - 1].Across)) >= AlongBendAxis && Math.Abs(axis.Dot(pieces[index].Across)) >= AlongBendAxis,
                    $"{what}: the ribbon turns {turn:0} degrees between pieces {index - 1} and {index} but its width is not along the axis of the bend (a flat ribbon cannot turn on its face)");
            }
        }
    }

    [Fact]
    public void A_lead_is_drawn_along_its_route_and_not_across_a_corner_of_it()
    {
        var path = Polyline(Vector3.Zero, Along, Sideways, new Vector3(Run + Run, Climb, Run));

        var pieces = CablePieces.Lead(path);

        Assert.All(path, point => Assert.True(DistanceToPieces(point, pieces) < StrayLimit, $"a lead strays from its route at {point}"));
        Assert.All(pieces.SelectMany(piece => new[] { piece.From, piece.To }), point => Assert.True(path.Min(sample => sample.DistanceTo(point)) < StrayLimit, $"a piece ends off the route at {point}"));
    }

    private static void AssertTurnKeepsItsFold(Vector3 corner, Vector3 end, string what)
    {
        // a run out along X, a corner, then on to the end
        var path = Polyline(Vector3.Zero, corner, end);

        AssertRibbonKeepsItsFolds(CablePieces.Ribbon(path, CablePieces.PlugAcross(Vector3.Right), CablePieces.PlugAcross((end - corner).Normalized())), what);
    }

    [Fact]
    public void A_ribbon_turning_flat_at_a_right_angle_bends_across_its_thickness_with_its_width_along_the_axis_of_the_bend() => AssertTurnKeepsItsFold(Along, Sideways, "a turn along the board");

    [Fact]
    public void A_ribbon_turning_up_at_a_right_angle_bends_across_its_thickness() => AssertTurnKeepsItsFold(Along, Up, "a climb");

    [Fact]
    public void A_ribbon_climbing_then_turning_flat_bends_across_its_thickness() => AssertTurnKeepsItsFold(Up, UpAndAcross, "a climb then a turn");

    [Fact]
    public void A_ribbon_with_two_turns_about_different_axes_twists_between_them()
    {
        var path = Polyline(Vector3.Zero, Along, Sideways, new Vector3(Run, Climb, Run));

        AssertRibbonKeepsItsFolds(CablePieces.Ribbon(path, CablePieces.PlugAcross(Vector3.Right), CablePieces.PlugAcross(Vector3.Up)), "an S of two turns");
    }

    // Kieron, 22 Dec 2026: "look at floppy ribbon its vertical as it nears the floppy to fold at rightangles". The router's route: straight out of each plug, then a sideways turn at once.
    [Fact]
    public void A_ribbon_leaves_and_arrives_at_its_plugs_flat_with_its_twists_and_turns_farther_back()
    {
        // out of a plug that points along X, a sideways turn, a run, and into a plug that points along Z
        var exit = new Vector3(GridRouter.RibbonExitLength, 0, 0);
        var turn = exit + new Vector3(0, Climb, 0);
        var plug = turn + new Vector3(Run, 0, GridRouter.RibbonExitLength);
        var path = Polyline(Vector3.Zero, exit, turn, turn + new Vector3(Run, 0, 0), plug);
        var (startAcross, endAcross) = (CablePieces.PlugAcross(Vector3.Right), CablePieces.PlugAcross(Vector3.Back));

        var pieces = CablePieces.Ribbon(path, startAcross, endAcross);

        AssertFlatEnd(pieces[0], Vector3.Zero, Vector3.Right, startAcross);
        AssertFlatEnd(new CablePiece(pieces[^1].To, pieces[^1].From, pieces[^1].Across), plug, -(plug - (turn + new Vector3(Run, 0, 0))).Normalized(), endAcross);
        AssertRibbonKeepsItsFolds(pieces, "a flat-ended ribbon");
    }

    private static void AssertFlatEnd(CablePiece end, Vector3 plug, Vector3 away, Vector3 across)
    {
        Assert.True(end.From.DistanceTo(plug) < RightAngleTolerance, $"the piece starts at {end.From}, not at the plug");
        Assert.True((end.To - end.From).Normalized().Dot(away) > AlongBendAxis, $"the end runs {(end.To - end.From).Normalized()}, not {away}");
        Assert.True(end.From.DistanceTo(end.To) >= CablePieces.FlatEnd - RightAngleTolerance * RightAngleTolerance, "the flat end is too short");
        Assert.True(Math.Abs(end.Across.Dot(across)) > 1 - RightAngleTolerance * RightAngleTolerance, $"the end's width lies along {end.Across}, not the plug's {across}");
    }

    [Fact]
    public void A_ribbon_too_short_for_two_flat_ends_is_still_drawn()
    {
        var path = Polyline(Vector3.Zero, new Vector3(CablePieces.FlatEnd, 0, 0));

        Assert.NotEmpty(CablePieces.Ribbon(path, Vector3.Back, Vector3.Back));
    }
}
