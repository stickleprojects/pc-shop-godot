using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using PcShop.Core.Parts;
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

    // The slot direction rule, in the part's own model: a motherboard, power supply or ISA slot points up (+Y), a drive bay's out of the front (+Z), the fan's out of the side (+X).
    // Every shipped part's slots are read from its own .glb, the test library's too: each must be in the data, and each must face the way its kind of slot says.
    public static IEnumerable<object[]> LibraryNames => LibraryChecks.Names;

    [Theory]
    [MemberData(nameof(LibraryNames))]
    public void Every_slot_of_every_part_in_a_library_is_in_its_model_and_its_data_and_faces_the_way_the_rule_says(string name)
    {
        Assert.Empty(LibraryChecks.SlotProblems(LibraryChecks.Libraries[name]));
    }

    [Fact]
    public void The_shipped_slots_read_from_their_models_face_where_the_rule_says_written_out()
    {
        AssertFaces("base/case/at-desktop", "slot.motherboard", Vector3.Up);
        AssertFaces("base/case/at-desktop", "slot.power_supply", Vector3.Up);
        AssertFaces("base/case/at-desktop", "slot.bay_525_upper", Vector3.Back);
        AssertFaces("base/case/at-desktop", "slot.bay_525_lower", Vector3.Back);
        AssertFaces("base/case/at-desktop", "slot.bay_35", Vector3.Back);
        AssertFaces("base/motherboard/mb386", "slot.isa.1", Vector3.Up);
        AssertFaces("base/power-supply/abc1", "slot.fan", Vector3.Right);
        AssertFaces("base/drive-cage/cage525", "slot.drive_35", Vector3.Up);
    }

    private static void AssertFaces(string part, string slot, Vector3 expected)
    {
        using var model = GlbModel.OpenPart(part);
        Assert.True(model.UpAxis(slot).Dot(expected) >= LibraryChecks.SameDirection, $"{part}: {slot} faces {model.UpAxis(slot)}, not {expected}");
    }

    [Fact]
    public void A_slot_turned_the_wrong_way_fails_with_the_part_and_the_slot_named()
    {
        using var broken = BrokenLibrary.Make();
        var problems = LibraryChecks.SlotProblems(broken.Folder);
        var wrong = Assert.Single(problems, p => p.StartsWith("broken/case/turned-wrong: ", StringComparison.Ordinal));
        Assert.Contains("slot.bay_525_upper", wrong, StringComparison.Ordinal);
        Assert.Contains("drive-5.25", wrong, StringComparison.Ordinal);
        Assert.DoesNotContain(problems, p => p.StartsWith("broken/case/right-way: ", StringComparison.Ordinal));
        Assert.DoesNotContain(problems, p => p.StartsWith("broken/fan/", StringComparison.Ordinal));
    }

    [Fact]
    public void A_slot_missing_from_the_model_or_the_data_or_of_an_unknown_kind_fails_with_the_part_named()
    {
        using var broken = BrokenLibrary.Make();
        var problems = LibraryChecks.SlotProblems(broken.Folder);
        Assert.Contains(problems, p => p.StartsWith("broken/case/point-missing: ", StringComparison.Ordinal) && p.Contains("slot.bay_525_upper", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("broken/case/slot-undeclared: ", StringComparison.Ordinal) && p.Contains("slot_bay_525_upper", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("broken/case/odd-slot: ", StringComparison.Ordinal) && p.Contains("'cpu'", StringComparison.Ordinal));
    }

    [Fact]
    public void Each_kind_of_slot_has_the_direction_it_is_written_with()
    {
        PartSlot Slot(string takes) => new("slot.x", takes);
        Assert.Null(LibraryChecks.Direction("p", Slot("fan"), Vector3.Right));
        Assert.NotNull(LibraryChecks.Direction("p", Slot("fan"), Vector3.Up));
        Assert.Null(LibraryChecks.Direction("p", Slot("drive-3.5"), Vector3.Back));
        Assert.NotNull(LibraryChecks.Direction("p", Slot("drive-3.5"), Vector3.Forward));
        Assert.Null(LibraryChecks.Direction("p", Slot("drive-3.5"), Vector3.Up, inACase: false));
        Assert.NotNull(LibraryChecks.Direction("p", Slot("drive-3.5"), Vector3.Back, inACase: false));
        Assert.Null(LibraryChecks.Direction("p", Slot("isa"), Vector3.Up));
        Assert.NotNull(LibraryChecks.Direction("p", Slot("isa"), Vector3.Down));
    }
}
