using System;
using System.Collections.Generic;
using Godot;
using Xunit;

namespace PcShop.Core.Tests;

public class CaseBoundsTests
{
    private static readonly Vector3 Axis = new(0.5f, 0.9f, -0.25f);

    // Two boxes: one from 0.2 to 0.4 high, one from 0.3 to 0.8 high, so the case spans 0.2 to 0.8.
    private static readonly Aabb Low = new(new Vector3(-1, 0.2f, -1), new Vector3(2, 0.2f, 2));
    private static readonly Aabb High = new(new Vector3(-1, 0.3f, -1), new Vector3(2, 0.5f, 2));
    private const float MiddleOfCase = 0.5f;
    private const float Epsilon = 1e-6f;

    [Fact]
    public void The_centre_is_on_the_axis_half_way_between_the_lowest_and_highest_points()
    {
        var centre = CaseBounds.Centre(Axis, new[] { Low, High });
        Assert.Equal(Axis.X, centre.X);
        Assert.Equal(Axis.Z, centre.Z);
        Assert.Equal(MiddleOfCase, centre.Y, Epsilon);
    }

    [Fact]
    public void The_order_of_the_boxes_does_not_matter()
    {
        Assert.Equal(CaseBounds.Centre(Axis, new[] { Low, High }), CaseBounds.Centre(Axis, new[] { High, Low }));
    }

    [Fact]
    public void One_box_gives_the_middle_of_its_height()
    {
        Assert.Equal(Low.Position.Y + (Low.Size.Y / 2), CaseBounds.Centre(Axis, new[] { Low }).Y, Epsilon);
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
}
