using System;
using System.Collections.Generic;
using Godot;
using PcShop.Core.Chassis;
using Xunit;

namespace PcShop.Core.Tests;

public class CaseBoundsTests
{
    private static readonly Vector3 Axis = new(0.5f, 0.9f, -0.25f);

    // Two overlapping boxes: the case spans from the bottom of the lower one to the top of the higher one.
    private static readonly Aabb Low = new(new Vector3(-1, 0.2f, -1), new Vector3(2, 0.2f, 2));
    private static readonly Aabb High = new(new Vector3(-1, 0.3f, -1), new Vector3(2, 0.5f, 2));
    // Chosen, not derived: how many boxes a cluster may hold in each case below, and where a third box lies, well clear of the other two.
    private const int RoomForTwo = 2;
    private const int RoomForThree = 3;
    private const float ClearOfTheOthers = 5;

    private static readonly float MiddleOfCase = (Low.Position.Y + High.End.Y) / 2;

    [Fact]
    public void The_centre_is_on_the_axis_half_way_between_the_lowest_and_highest_points()
    {
        var centre = CaseBounds.Centre(Axis, new[] { Low, High });
        Assert.Equal(Axis.X, centre.X);
        Assert.Equal(Axis.Z, centre.Z);
        Assert.Equal(MiddleOfCase, centre.Y, TestValues.Precision);
    }

    [Fact]
    public void The_order_of_the_boxes_does_not_matter()
    {
        Assert.Equal(CaseBounds.Centre(Axis, new[] { Low, High }), CaseBounds.Centre(Axis, new[] { High, Low }));
    }

    [Fact]
    public void One_box_gives_the_middle_of_its_height()
    {
        Assert.Equal(Low.GetCenter().Y, CaseBounds.Centre(Axis, new[] { Low }).Y, TestValues.Precision);
    }

    [Fact]
    public void With_no_boxes_the_centre_is_the_axis_itself()
    {
        Assert.Equal(Axis, CaseBounds.Centre(Axis, new List<Aabb>()));
    }

    [Fact]
    public void No_list_of_boxes_is_refused()
    {
        Assert.Throws<ArgumentNullException>(() => CaseBounds.Centre(Axis, null!));
    }

    [Fact]
    public void The_union_holds_every_box()
    {
        var union = CaseBounds.Union(new[] { Low, High });
        Assert.NotNull(union);
        Assert.Equal(Low.Position.Y, union!.Value.Position.Y, TestValues.Precision);
        Assert.Equal(High.End.Y, union.Value.End.Y, TestValues.Precision);
    }

    [Fact]
    public void One_box_is_its_own_union_and_no_boxes_have_none()
    {
        Assert.Equal(Low, CaseBounds.Union(new[] { Low }));
        Assert.Null(CaseBounds.Union(new List<Aabb>()));
        Assert.Throws<ArgumentNullException>(() => CaseBounds.Union(null!));
    }

    [Fact]
    public void Few_enough_boxes_are_kept_as_they_are()
    {
        Assert.Equal(new[] { Low, High }, CaseBounds.Cluster(new[] { Low, High }, RoomForTwo));
        Assert.Equal(new[] { Low }, CaseBounds.Cluster(new[] { Low }, RoomForThree));
        Assert.Empty(CaseBounds.Cluster(new List<Aabb>(), RoomForTwo));
    }

    [Fact]
    public void Too_many_boxes_keep_the_first_ones_and_merge_the_rest_into_the_last()
    {
        var third = new Aabb(Vector3.One * ClearOfTheOthers, Vector3.One);
        var clustered = CaseBounds.Cluster(new[] { Low, High, third }, RoomForTwo);
        Assert.Equal(RoomForTwo, clustered.Count);
        Assert.Equal(Low, clustered[0]);
        Assert.Equal(High.Merge(third), clustered[1]);
        Assert.Single(CaseBounds.Cluster(new[] { Low, High, third }, 1));
    }

    [Fact]
    public void Clustering_needs_boxes_and_room_for_at_least_one()
    {
        Assert.Throws<ArgumentNullException>(() => CaseBounds.Cluster(null!, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => CaseBounds.Cluster(new[] { Low }, 0));
    }
}
