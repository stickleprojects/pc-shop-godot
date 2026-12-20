using System;
using Godot;
using PcShop.Core.Parts;
using PcShop.Presentation;
using Xunit;

namespace PcShop.Core.Tests;

public class PartsBoxLayoutTests
{
    // The sizes are the tests' own choice: a box with room beside and above a part, and a part about the size of a card lying flat.
    private const float FloorTop = 0.006f;
    private const float InsideWidth = 0.154f;
    private const float InsideDepth = 0.254f;
    private const float InsideHeight = 0.054f;
    private const float PartWidth = 0.094f;
    private const float PartDepth = 0.22f;
    private const float PartHeight = 0.04f;
    private const int Pair = 2; // the smallest count at which parts have neighbours
    private const int LargeCount = 500; // far more parts than the box has room to stack at the full step
    private const float Slack = 1e-5f; // float rounding of the sums

    private static readonly Aabb Inside = new(new Vector3(-InsideWidth / 2, FloorTop, -InsideDepth / 2), new Vector3(InsideWidth, InsideHeight, InsideDepth));
    private static readonly Aabb Part = new(new Vector3(-PartWidth / 2, 0, -PartDepth / 2), new Vector3(PartWidth, PartHeight, PartDepth));

    private static Aabb Placed(int index, int count) => new(Part.Position + PartsBoxLayout.Place(index, count, Inside, Part), Part.Size);

    [Fact]
    public void Every_part_lies_inside_the_box_whatever_the_count()
    {
        for (var count = 1; count <= LargeCount; count++)
        {
            for (var index = 0; index < count; index++)
            {
                var placed = Placed(index, count);
                Assert.True(Inside.Grow(Slack).Encloses(placed), $"part {index} of {count} leaves the box");
            }
        }
    }

    [Fact]
    public void Neighbours_never_lie_in_the_same_place()
    {
        for (var count = Pair; count <= LargeCount; count++)
        {
            for (var index = 1; index < count; index++)
            {
                Assert.NotEqual(PartsBoxLayout.Place(index - 1, count, Inside, Part), PartsBoxLayout.Place(index, count, Inside, Part));
            }
        }
    }

    [Fact]
    public void The_first_part_lies_on_the_floor_in_the_middle()
    {
        var placed = Placed(0, 1);
        Assert.Equal(Inside.Position.Y, placed.Position.Y, TestValues.Precision);
        Assert.Equal(Inside.GetCenter().X, placed.GetCenter().X, TestValues.Precision);
        Assert.Equal(Inside.GetCenter().Z, placed.GetCenter().Z, TestValues.Precision);
    }

    [Fact]
    public void A_part_keeps_its_side_when_another_arrives_and_the_second_lies_higher_than_the_first()
    {
        const int Trio = Pair + 1;
        Assert.Equal(Placed(1, Pair).Position.X, Placed(1, Trio).Position.X, TestValues.Precision);
        Assert.True(Placed(1, Pair).Position.Y > Placed(0, Pair).Position.Y);
        Assert.NotEqual(Placed(1, Trio).Position.X, Placed(Pair, Trio).Position.X);
    }

    [Fact]
    public void The_inside_is_the_floors_top_up_to_the_wall_tops()
    {
        const float WallTop = FloorTop + InsideHeight;
        var floor = new Aabb(new Vector3(Inside.Position.X, 0, Inside.Position.Z), new Vector3(InsideWidth, FloorTop, InsideDepth));
        var inside = PartsBoxLayout.Inside(floor, WallTop);
        Assert.Equal(floor.End.Y, inside.Position.Y, TestValues.Precision);
        Assert.Equal(WallTop, inside.End.Y, TestValues.Precision);
        Assert.Equal(floor.Size.X, inside.Size.X);
        Assert.Equal(floor.Size.Z, inside.Size.Z);
    }

    [Fact]
    public void A_part_that_is_not_there_is_a_programming_error()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PartsBoxLayout.Place(0, 0, Inside, Part));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartsBoxLayout.Place(-1, 1, Inside, Part));
        Assert.Throws<ArgumentOutOfRangeException>(() => PartsBoxLayout.Place(1, 1, Inside, Part));
    }
}
