using System;
using Godot;
using PcShop.Core.Cables;
using PcShop.Domain.Cables;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Which connector a drop meant (change 0038, R3): the outlets of the supply are a few millimetres apart, so the pick looks at kind and freeness, not only at distance.</summary>
public class ConnectorPickTests
{
    // Distances in metres from the click: well inside the reach, a few millimetres further, and beyond it.
    private const float Close = 0.002f;
    private const float Further = 0.006f;
    private const float JustBeyond = 0.001f;
    private const float Far = ConnectorPick.Reach + JustBeyond;

    private static Connector Of(string kind, bool taken)
    {
        var connector = new Connector(kind + (taken ? "-taken" : "-free"), kind, isSource: false);
        if (taken)
        {
            var cable = new Cable("c", "C", [kind, kind]);
            cable.Plugs[0].TryPlugIn(connector);
        }

        return connector;
    }

    [Fact]
    public void The_nearest_connector_within_reach_is_meant_whatever_its_kind()
    {
        var near = Of(ConnectorKinds.P9, taken: false);
        var further = Of(ConnectorKinds.P8, taken: false);

        Assert.Same(near, ConnectorPick.Nearest([new ConnectorCandidate(further, Further), new ConnectorCandidate(near, Close)]));
    }

    [Fact]
    public void A_connector_beyond_the_reach_is_not_meant_and_none_at_all_gives_none()
    {
        var far = Of(ConnectorKinds.P8, taken: false);

        Assert.Null(ConnectorPick.Nearest([new ConnectorCandidate(far, Far)]));
        Assert.Null(ConnectorPick.Nearest([]));
        Assert.Throws<ArgumentNullException>(() => ConnectorPick.Nearest(null!));
    }

    // The board's power blocks (mb386 build.py, _power_connectors): 40 mm long and 12 mm across, the connector point in the middle of the inner side. A player who sees the block from the
    // front of the case clicks its front face: the middle of that face is half the block's length along it and half its width across from the point.
    private const float PowerBlockHalfLength = 0.020f;
    private const float PowerBlockHalfWidth = 0.006f;

    [Fact]
    public void A_click_on_the_face_of_the_boards_power_block_that_the_player_sees_means_its_connector()
    {
        var p9 = Of(ConnectorKinds.P9, taken: false);
        var frontFaceMiddle = MathF.Sqrt((PowerBlockHalfLength * PowerBlockHalfLength) + (PowerBlockHalfWidth * PowerBlockHalfWidth));

        Assert.Same(p9, ConnectorPick.Nearest([new ConnectorCandidate(p9, frontFaceMiddle)]));
    }

    // A ray down the z axis from 1 m out; a point 5 mm off it.
    private const float Off = 0.005f;
    private const float Out = 1f;

    // Decimal places the distances agree to: far finer than a millimetre.
    private const int Places = 5;

    [Fact]
    public void The_distance_from_a_ray_is_across_it_and_from_its_origin_for_a_point_behind_it()
    {
        var origin = new Vector3(0, 0, Out);

        Assert.Equal(Off, ConnectorPick.FromRay(new Vector3(Off, 0, 0), origin, Vector3.Forward * Out), Places);
        Assert.Equal(0f, ConnectorPick.FromRay(Vector3.Zero, origin, Vector3.Forward), Places);
        Assert.Equal(Out, ConnectorPick.FromRay(new Vector3(0, 0, Out + Out), origin, Vector3.Forward), Places);
    }

    // Chosen, not derived: a ray straight down from 0.3 m above the board, and a surface it meets 0.25 m along it; a connector 0.1 m past that surface, directly under the click.
    private const float Height = 0.3f;
    private const float SurfaceDistance = 0.25f;
    private const float PastTheSurface = 0.1f;
    private const int Decimals = 4;
    private const float HalfTheReach = 0.5f;

    // Kieron's playtest, 21 Dec 2026 (finding 5): a plug dropped on the board next to the drive cage plugged into the supply's outlet that lay behind the click's surface.
    [Fact]
    public void A_connector_deeper_along_the_ray_than_the_surface_the_click_met_is_not_meant()
    {
        var origin = new Vector3(0, Height, 0);
        var down = Vector3.Down;
        var behind = origin + (down * (SurfaceDistance + PastTheSurface));
        var onTheSurface = origin + (down * SurfaceDistance);

        Assert.True(float.IsPositiveInfinity(ConnectorPick.FromRay(behind, origin, down, SurfaceDistance)));
        Assert.Equal(0f, ConnectorPick.FromRay(onTheSurface, origin, down, SurfaceDistance), Decimals);
        Assert.Equal(0f, ConnectorPick.FromRay(behind, origin, down, null), Decimals);
        Assert.Equal(0f, ConnectorPick.FromRay(behind, origin, down), Decimals);
    }

    [Fact]
    public void A_connector_a_little_past_the_surface_is_still_meant_so_that_a_block_whose_point_lies_inside_it_is_found()
    {
        var origin = new Vector3(0, Height, 0);
        var inside = origin + (Vector3.Down * (SurfaceDistance + (ConnectorPick.Reach * HalfTheReach)));

        Assert.Equal(0f, ConnectorPick.FromRay(inside, origin, Vector3.Down, SurfaceDistance), Decimals);
    }
}
