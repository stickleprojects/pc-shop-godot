using System;
using Xunit;

namespace PcShop.Core.Tests;

public class SlotPointsTests
{
    private const string Part = "base/case/at-desktop";

    [Fact]
    public void Each_declared_slot_is_found_under_its_godot_name()
    {
        Assert.Null(SlotPoints.MissingFromModel(Part, ["slot.bay_525_upper", "slot.isa.1"], ["case", "slot_isa_1", "slot_bay_525_upper"]));
        Assert.Null(SlotPoints.MissingFromModel(Part, [], ["case"]));
    }

    [Fact]
    public void A_slot_in_the_data_but_not_in_the_model_is_named_with_its_part()
    {
        var error = SlotPoints.MissingFromModel(Part, ["slot.bay_525_upper", "slot.bay_9"], ["slot_bay_525_upper", "slot.bay_9_not_godot_form"]);
        Assert.Equal("base/case/at-desktop: the data has the slot 'slot.bay_9' but the model has no such point", error);
    }

    [Fact]
    public void A_slot_point_in_the_model_but_not_in_the_data_is_named_with_its_part()
    {
        var error = SlotPoints.MissingFromData(Part, ["slot.bay_525_upper"], ["case", "slot_bay_525_upper", "slot_isa_1"]);
        Assert.Equal("base/case/at-desktop: the model has the slot point 'slot_isa_1' but the data does not declare it", error);
    }

    [Fact]
    public void Nodes_that_are_not_slot_points_are_not_slots()
    {
        Assert.Null(SlotPoints.MissingFromData(Part, [], ["hard_disk", "screw_M3_01", "slotted_cover"]));
        Assert.Null(SlotPoints.MissingFromData(Part, ["slot.bay_525_upper"], ["slot_bay_525_upper"]));
    }

    [Fact]
    public void Null_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => SlotPoints.MissingFromModel(null!, [], []));
        Assert.Throws<ArgumentNullException>(() => SlotPoints.MissingFromModel(Part, null!, []));
        Assert.Throws<ArgumentNullException>(() => SlotPoints.MissingFromModel(Part, [], null!));
        Assert.Throws<ArgumentNullException>(() => SlotPoints.MissingFromData(null!, [], []));
        Assert.Throws<ArgumentNullException>(() => SlotPoints.MissingFromData(Part, null!, []));
        Assert.Throws<ArgumentNullException>(() => SlotPoints.MissingFromData(Part, [], null!));
    }
}
