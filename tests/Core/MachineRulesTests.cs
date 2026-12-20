using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using PcShop.Core.Checks;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>How <see cref="MachineRules"/> reads <c>data/machine_rules.json</c> (docs/model-data.md): each slot type's opening and standard size, and an error that names the key.</summary>
public class MachineRulesTests
{
    private const double Centred = 0.5; // a centred room starts half its size before the point

    private static string Shipped => File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", "machine_rules.json"));

    [Fact]
    public void The_shipped_rules_are_valid_and_the_drive_bay_fixes_only_its_width()
    {
        var rules = MachineRules.Parse(Shipped).Value;
        var bay = rules.SlotType("drive-5.25")!;
        Assert.Equal([Measurements.Width], bay.Opening.Keys);
        Assert.NotEmpty(bay.Standard);
        Assert.False(string.IsNullOrWhiteSpace(bay.StandardSource));
    }

    [Fact]
    public void Every_slot_type_a_shipped_part_has_or_fits_has_an_entry()
    {
        var rules = MachineRules.Parse(Shipped).Value;
        foreach (var file in Directory.GetFiles(TestParts.Shipped, "part.json", SearchOption.AllDirectories))
        {
            using var part = JsonDocument.Parse(File.ReadAllText(file));
            var types = part.RootElement.TryGetProperty("slots", out var slots) ? slots.EnumerateArray().Select(slot => slot.GetProperty("takes").GetString()!) : [];
            var fits = part.RootElement.TryGetProperty("fits", out var one) ? [one.GetString()!] : Array.Empty<string>();
            foreach (var type in types.Concat(fits))
            {
                Assert.True(rules.SlotType(type) is not null, $"{file}: machine_rules.json has no slot type '{type}'");
            }
        }
    }

    [Fact]
    public void A_standard_size_comes_with_the_source_it_is_taken_from()
    {
        var rules = MachineRules.Parse(MachineTestData.RulesText()).Value;
        Assert.Equal(MachineTestData.StandardSource, rules.SlotType(MachineTestData.DriveSlotType)!.StandardSource);
        Assert.Null(rules.SlotType(MachineTestData.CardSlotType)!.StandardSource);
        Assert.Null(rules.SlotType("no-such-type"));
        Assert.Contains(MachineTestData.CardSlotType, rules.SlotTypeNames);
        Assert.Throws<ArgumentNullException>(() => rules.SlotType(null!));
        Assert.Throws<ArgumentNullException>(() => MachineRules.Parse(null!));
    }

    [Fact]
    public void A_room_starts_centred_unless_the_slot_type_says_where_and_a_label_is_the_types_own_or_the_default()
    {
        var rules = MachineRules.Parse(Shipped).Value;
        var isa = rules.SlotType("isa")!;
        Assert.Equal(0, isa.RoomStart(Measurements.Reach, 1));
        Assert.Equal(-Centred, isa.RoomStart(Measurements.Width, 1));
        Assert.Equal("height", isa.Label(Measurements.Reach));
        Assert.Equal("length", isa.Label(Measurements.Length));
        Assert.Equal("width", isa.Label(Measurements.Width));
        Assert.Equal(["case", "drive-cage"], rules.Containers);
        Assert.True(isa.SitIn > 0);
        Assert.False(string.IsNullOrWhiteSpace(rules.SlotType("power-supply")!.StandardSource));
        Assert.False(string.IsNullOrWhiteSpace(isa.StandardSource));
    }

    [Theory]
    [InlineData("""{ }""", "missing 'slotTypes'")]
    [InlineData("""{ "slotTypes": 1 }""", "'slotTypes' must be an object")]
    [InlineData("""{ "slotTypes": {} }""", "'slotTypes' must hold at least one slot type")]
    [InlineData("""{ "slotTypes": { "a": {} } }""", "missing 'slotTypes.a.opening'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": { "height": 1 } } } }""", "'slotTypes.a.opening.height' is not a measurement the check knows")]
    [InlineData("""{ "slotTypes": { "a": { "opening": { "width": "wide" } } } }""", "'slotTypes.a.opening.width' must be a number")]
    [InlineData("""{ "slotTypes": { "a": { "opening": { "width": 0 } } } }""", "'slotTypes.a.opening.width' must be a number more than 0")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "standard": {} } } }""", "missing 'slotTypes.a.standard.sizes'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "standard": { "sizes": {}, "source": "s" } } } }""", "'slotTypes.a.standard.sizes' must hold at least one measurement")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "standard": { "sizes": { "width": 1 } } } } }""", "missing 'slotTypes.a.standard.source'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "standard": { "sizes": { "width": 1 }, "source": "" } } } }""", "'slotTypes.a.standard.source' must not be empty")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "standard": { "sizes": { "width": 1 }, "source": "s", "extra": 1 } } } }""", "unknown key 'slotTypes.a.standard.extra'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "exceptions": [] } } }""", "unknown key 'slotTypes.a.exceptions'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {} } } }""", "missing 'touchAllowance'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {} } }, "touchAllowance": 0 }""", "'touchAllowance' must be a number more than 0")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {} } }, "touchAllowance": 0.001, "containers": [], "other": 1 }""", "unknown key 'other'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {} } }, "touchAllowance": 0.001 }""", "missing 'containers'")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {} } }, "touchAllowance": 0.001, "containers": [""] }""", "'containers[0]' must be a non-empty text")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "sitIn": 0 } }, "touchAllowance": 0.001, "containers": [] }""", "'slotTypes.a.sitIn' must be a number more than 0")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "labels": { "colour": "red" } } }, "touchAllowance": 0.001, "containers": [] }""", "'slotTypes.a.labels.colour' is not a measurement the check knows")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "labels": { "reach": "" } } }, "touchAllowance": 0.001, "containers": [] }""", "'slotTypes.a.labels.reach' must not be empty")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "standard": { "sizes": { "width": 1 }, "source": "s", "starts": { "length": 0 } } } }, "touchAllowance": 0.001, "containers": [] }""", "'slotTypes.a.standard.starts.length' needs a standard size")]
    [InlineData("""{ "slotTypes": { "a": { "opening": {}, "standard": { "sizes": { "width": 1 }, "source": "s", "starts": { "width": "left" } } } }, "touchAllowance": 0.001, "containers": [] }""", "'slotTypes.a.standard.starts.width' must be a number")]
    [InlineData("""{ not json""", "the rules are not valid JSON")]
    public void A_rules_file_that_is_wrong_is_refused_naming_the_key(string json, string error)
    {
        var read = MachineRules.Parse(json);
        Assert.False(read.IsValid);
        Assert.StartsWith(error, read.Error, StringComparison.Ordinal);
    }
}
