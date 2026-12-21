using System;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class PartsBoxTests
{
    private sealed class OtherPart : IPart
    {
        public UnitId Unit { get; } = TestMachines.NewUnit();

        public string ModelId => "base/hard-disk/hd40";

        public string? Fits => "drive-3.5";
    }

    [Fact]
    public void Parts_of_different_kinds_are_all_held_in_the_order_they_were_put_in()
    {
        var box = new PartsBox();
        IPart[] parts = { Card.DeadVga, new OtherPart() };
        foreach (var part in parts)
        {
            box.Put(part);
        }

        Assert.Equal(parts.Length, box.Count);
        Assert.Same(parts[0], box.At(0));
        Assert.Same(parts[1], box.At(1));
    }

    [Fact]
    public void Taking_one_part_leaves_the_other_in_place()
    {
        var box = new PartsBox();
        var other = new OtherPart();
        box.Put(Card.DeadVga);
        box.Put(other);
        Assert.Same(Card.DeadVga, box.TakeAt(0));
        Assert.Equal(1, box.Count);
        Assert.Same(other, box.At(0));
        Assert.Same(other, box.TakeAt(0));
        Assert.Equal(0, box.Count);
    }

    [Fact]
    public void Two_equal_cards_are_taken_one_at_a_time()
    {
        var box = new PartsBox();
        box.Put(Card.DeadVga);
        box.Put(Card.DeadVga);
        Assert.Same(Card.DeadVga, box.TakeAt(0));
        Assert.Equal(1, box.Count);
        Assert.Same(Card.DeadVga, box.TakeAt(0));
        Assert.Equal(0, box.Count);
    }

    [Fact]
    public void A_part_is_found_and_taken_by_its_hidden_id_and_two_cards_of_one_model_stay_apart()
    {
        var box = new PartsBox();
        var ids = new UnitIds();
        var first = Card.Working(ids.Next());
        var second = Card.Working(ids.Next());
        box.Put(first);
        box.Put(second);
        Assert.NotEqual(first.Unit, second.Unit);
        Assert.Same(second, box.Find(second.Unit));
        Assert.Null(box.Find(TestMachines.NewUnit()));
        Assert.Same(second, box.TakeById(second.Unit));
        Assert.Equal(1, box.Count);
        Assert.Same(first, box.At(0));
        Assert.Throws<ArgumentException>(() => box.TakeById(second.Unit));
    }

    [Fact]
    public void The_box_holds_any_number_of_parts()
    {
        const int Many = 1000; // far more than a bench would ever hold: the box never refuses
        var box = new PartsBox();
        for (var i = 0; i < Many; i++)
        {
            box.Put(Card.WorkingVga);
        }

        Assert.Equal(Many, box.Count);
    }

    [Fact]
    public void Each_put_and_take_is_announced()
    {
        const int PutAndTake = 2;
        var box = new PartsBox();
        var changes = 0;
        box.Changed += () => changes++;
        box.Put(Card.DeadVga);
        box.TakeAt(0);
        Assert.Equal(PutAndTake, changes);
    }

    [Fact]
    public void A_part_that_is_not_there_is_a_programming_error()
    {
        var box = new PartsBox();
        box.Put(Card.DeadVga);
        Assert.Throws<ArgumentOutOfRangeException>(() => box.At(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => box.At(box.Count));
        Assert.Throws<ArgumentOutOfRangeException>(() => box.TakeAt(box.Count));
        Assert.Throws<ArgumentNullException>(() => box.Put(null!));
    }
}
