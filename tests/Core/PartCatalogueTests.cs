using System;
using System.Collections.Generic;
using System.IO;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

public class PartCatalogueTests
{
    private const string DiskId = "test/hard-disk/d1";
    private const string ShippedDiskId = "base/hard-disk/hd40";
    private const int ShippedScrews = 2; // each of the cage, the disk and the floppy drive (0036)
    private const int ShippedMegabytes = 40; // today's disk, written out here and not read from the file (0019 AC3)

    private const string PowerSupplyId = "test/power-supply/p1";
    private const string FanId = "test/fan/f1";
    private const string ShippedFanId = "base/fan/f80";
    private const string ShippedPowerSupplyId = "base/power-supply/abc1";
    private const double ShippedFanDecibels = 2.5; // today's fan, written out here and not read from its file (0019 AC3)
    private const double QuietFanDecibels = 1.5; // the fixture fan test/fan/quiet: quieter than the shipped one

    private static PartCatalogue Of(string text) => new(id => id == DiskId ? text : null);

    private static PartCatalogue OfPowerSupply(string slots) =>
        new(id => id == PowerSupplyId ? $"{{ \"name\": \"Supply\", \"fits\": \"power-supply\", \"slots\": {slots} }}" : null);

    private static PartCatalogue OfFan(string facts) => new(id => id == FanId ? $"{{ \"name\": \"Fan\", \"fits\": \"fan\"{facts} }}" : null);

    private static string Disk(string facts = "\"megabytes\": 40") => $"{{ \"name\": \"Disk\", \"fits\": \"drive-5.25\", {facts} }}";

    [Fact]
    public void The_shipped_hard_disk_has_its_name_its_fit_and_its_size()
    {
        var part = TestParts.Catalogue.Find(ShippedDiskId).Value;
        Assert.Equal(ShippedDiskId, part.Id);
        Assert.Equal("hard-disk", part.Kind);
        Assert.Equal("Hard disk", part.Name);
        Assert.Equal("drive-3.5", part.Fits);
        Assert.Equal(ShippedMegabytes, part.Facts[PartKinds.Megabytes]);
    }

    [Fact]
    public void A_part_may_say_how_many_screws_hold_it_a_whole_number_of_one_or_more_and_has_none_otherwise()
    {
        Assert.Equal(0, Of(Disk()).Find(DiskId).Value.Screws);
        Assert.Equal(ShippedScrews, Of(Disk("\"megabytes\": 40, \"screws\": 2")).Find(DiskId).Value.Screws);
        Assert.Equal(ShippedScrews, TestParts.Catalogue.Find(ShippedDiskId).Value.Screws);
        foreach (var bad in new[] { "0", "-1", "1.5", "\"two\"" })
        {
            var found = Of(Disk($"\"megabytes\": 40, \"screws\": {bad}")).Find(DiskId);
            Assert.False(found.IsValid);
            Assert.Contains("screws", found.Error, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_shipped_fan_has_its_name_its_fit_and_its_volume()
    {
        var part = TestParts.Catalogue.Find(ShippedFanId).Value;
        Assert.Equal("fan", part.Kind);
        Assert.Equal("Power supply fan", part.Name);
        Assert.Equal("fan", part.Fits);
        Assert.Equal(ShippedFanDecibels, part.Facts[PartKinds.VolumeDb]);
        Assert.Empty(part.Slots);
    }

    [Fact]
    public void The_shipped_power_supply_has_its_name_its_fit_and_a_slot_for_its_fan()
    {
        var part = TestParts.Catalogue.Find(ShippedPowerSupplyId).Value;
        Assert.Equal("power-supply", part.Kind);
        Assert.Equal("Power supply", part.Name);
        Assert.Equal("power-supply", part.Fits);
        Assert.Empty(part.Facts);
        Assert.Equal([new PartSlot("slot.fan", "fan")], part.Slots);
    }

    [Fact]
    public void A_part_of_a_kind_the_game_does_not_know_has_the_common_facts_only()
    {
        var floppy = TestParts.Catalogue.Find("base/floppy/fd144").Value;
        Assert.Equal("Floppy drive", floppy.Name);
        Assert.Equal("drive-3.5", floppy.Fits);
        Assert.Empty(floppy.Facts);
    }

    [Fact]
    public void A_valid_text_reads_as_a_part()
    {
        var part = Of(Disk()).Find(DiskId).Value;
        Assert.Equal(new Dictionary<string, double> { [PartKinds.Megabytes] = ShippedMegabytes }, part.Facts);
    }

    [Theory]
    [InlineData("hd40", "'hd40' is not a part id")]
    [InlineData("base/hard-disk/Hd40", "is not a part id")]
    public void An_id_that_is_not_a_part_id_is_refused(string id, string expected)
    {
        var result = TestParts.Catalogue.Find(id);
        Assert.False(result.IsValid);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_part_with_no_file_is_refused_with_its_id_first()
    {
        var result = TestParts.Catalogue.Find("base/hard-disk/nope");
        Assert.False(result.IsValid);
        Assert.StartsWith("base/hard-disk/nope: there is no such part", result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ \"fits\": \"drive-5.25\", \"megabytes\": 40 }", "missing 'name'")]
    [InlineData("{ \"name\": \"  \", \"fits\": \"drive-5.25\", \"megabytes\": 40 }", "'name' must not be empty")]
    [InlineData("{ \"name\": 7, \"fits\": \"drive-5.25\", \"megabytes\": 40 }", "'name' must be a text")]
    [InlineData("{ \"name\": \"Disk\", \"megabytes\": 40 }", "missing 'fits'")]
    [InlineData("{ \"name\": \"Disk\", \"fits\": \"\", \"megabytes\": 40 }", "'fits' must not be empty")]
    [InlineData("{ \"name\": \"Disk\", \"fits\": \"drive-5.25\" }", "missing 'megabytes'")]
    [InlineData("{ \"name\": \"Disk\", \"fits\": \"drive-5.25\", \"megabytes\": 0 }", "'megabytes' must be more than 0")]
    [InlineData("{ \"name\": \"Disk\", \"fits\": \"drive-5.25\", \"megabytes\": -5 }", "'megabytes' must be more than 0")]
    [InlineData("{ \"name\": \"Disk\", \"fits\": \"drive-5.25\", \"megabytes\": 4.5 }", "'megabytes' must be a whole number")]
    [InlineData("{ \"name\": \"Disk\", \"fits\": \"drive-5.25\", \"megabytes\": \"forty\" }", "'megabytes' must be a whole number")]
    [InlineData("{ \"name\": \"Disk\", \"fits\": \"drive-5.25\", \"megabytes\": 40, \"colour\": \"red\" }", "unknown key 'colour'")]
    [InlineData("[]", "the data must be one JSON object")]
    [InlineData("{ nope", "the part's data is not valid JSON")]
    public void Every_mistake_in_a_part_is_refused_with_the_part_id_first_and_the_fact_named(string text, string expected)
    {
        var result = Of(text).Find(DiskId);
        Assert.False(result.IsValid);
        Assert.StartsWith(DiskId + ": ", result.Error, StringComparison.Ordinal);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("", "missing 'volumeDb'")]
    [InlineData(", \"volumeDb\": -1", "'volumeDb' must be a number, 0 or more")]
    [InlineData(", \"volumeDb\": \"loud\"", "'volumeDb' must be a number")]
    [InlineData(", \"volumeDb\": 2, \"rpm\": 3000", "unknown key 'rpm'")]
    public void Every_mistake_in_a_fan_is_refused_with_the_part_id_first_and_the_fact_named(string facts, string expected)
    {
        var result = OfFan(facts).Find(FanId);
        Assert.False(result.IsValid);
        Assert.StartsWith(FanId + ": ", result.Error, StringComparison.Ordinal);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_fan_may_say_its_volume_is_zero()
    {
        Assert.Equal(0, OfFan(", \"volumeDb\": 0").Find(FanId).Value.Facts[PartKinds.VolumeDb]);
    }

    [Theory]
    [InlineData("[{ \"point\": \"slot.fan\", \"takes\": \"fan\" }]", true)]
    [InlineData("[{ \"point\": \"slot.a\", \"takes\": \"fan\" }, { \"point\": \"slot.b\", \"takes\": \"fan\" }]", true)]
    [InlineData("[]", false)]
    [InlineData("{}", false)]
    [InlineData("[{ \"takes\": \"fan\" }]", false)]
    [InlineData("[{ \"point\": \"slot.fan\" }]", false)]
    [InlineData("[{ \"point\": \"fan\", \"takes\": \"fan\" }]", false)]
    [InlineData("[{ \"point\": \"slot.fan\", \"takes\": \"\" }]", false)]
    [InlineData("[{ \"point\": \"slot.fan\", \"takes\": \"fan\", \"size\": 3 }]", false)]
    [InlineData("[{ \"point\": \"slot.fan\", \"takes\": \"fan\" }, { \"point\": \"slot.fan\", \"takes\": \"fan\" }]", false)]
    public void A_parts_slots_are_read_or_refused_with_the_part_id_first(string slots, bool valid)
    {
        var result = OfPowerSupply(slots).Find(PowerSupplyId);
        Assert.Equal(valid, result.IsValid);
        if (!valid)
        {
            Assert.StartsWith(PowerSupplyId + ": ", result.Error, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("[{ \"takes\": \"fan\" }]", "missing 'slots[0].point'")]
    [InlineData("[{ \"point\": \"slot.fan\" }]", "missing 'slots[0].takes'")]
    [InlineData("[{ \"point\": \"fan\", \"takes\": \"fan\" }]", "'slots[0].point' is not a slot: a slot's name starts with 'slot.'")]
    [InlineData("[{ \"point\": \"slot.fan\", \"takes\": \"\" }]", "'slots[0].takes' must not be empty")]
    [InlineData("[{ \"point\": \"slot.fan\", \"takes\": \"fan\", \"size\": 3 }]", "unknown key 'slots[0].size'")]
    [InlineData("[{ \"point\": \"slot.fan\", \"takes\": \"fan\" }, { \"point\": \"slot.fan\", \"takes\": \"fan\" }]", "'slots[1].point' names 'slot.fan' twice")]
    [InlineData("[]", "'slots' must hold at least one entry")]
    [InlineData("{}", "'slots' must be a list of objects")]
    public void Every_mistake_in_a_parts_slots_names_the_key(string slots, string expected)
    {
        Assert.Contains(expected, OfPowerSupply(slots).Find(PowerSupplyId).Error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_fixture_fans_with_a_bad_volume_are_refused()
    {
        Assert.Contains("missing 'volumeDb'", TestParts.Catalogue.Find("test/fan/vol-missing").Error, StringComparison.Ordinal);
        Assert.Contains("'volumeDb' must be a number, 0 or more", TestParts.Catalogue.Find("test/fan/vol-negative").Error, StringComparison.Ordinal);
        Assert.Contains("'volumeDb' must be a number", TestParts.Catalogue.Find("test/fan/vol-text").Error, StringComparison.Ordinal);
        Assert.Equal(QuietFanDecibels, TestParts.Catalogue.Find("test/fan/quiet").Value.Facts[PartKinds.VolumeDb]);
    }

    [Fact]
    public void The_fixture_parts_with_a_bad_size_are_refused()
    {
        Assert.Contains("'megabytes' must be more than 0", TestParts.Catalogue.Find("test/hard-disk/mb-zero").Error, StringComparison.Ordinal);
        Assert.Contains("missing 'megabytes'", TestParts.Catalogue.Find("test/hard-disk/mb-missing").Error, StringComparison.Ordinal);
    }

    private const string CaseId = "test/case/c1";
    private const string CardId = "test/graphics-card/g1";

    private static PartCatalogue OfCase(string text) => new(id => id == CaseId ? text : null);

    private static PartCatalogue OfCard(string text) => new(id => id == CardId ? text : null);

    [Fact]
    public void The_shipped_motherboard_card_and_case_have_their_names_fits_facts_price_and_slots()
    {
        const int ShippedCardPrice = 45; // today's card, written out here and not read from its file (0019 AC3)
        const double ShippedNoiseReduction = 4.5; // today's case
        var board = TestParts.Catalogue.Find("base/motherboard/mb386").Value;
        Assert.Equal(("Motherboard", "motherboard"), (board.Name, board.Fits));
        Assert.Equal(
            [new PartSlot("slot.cpu", "cpu-socket"), new PartSlot("slot.memory.1", "memory-30pin"), new PartSlot("slot.memory.2", "memory-30pin"), new PartSlot("slot.memory.3", "memory-30pin"), new PartSlot("slot.memory.4", "memory-30pin"),
                new PartSlot("slot.isa.1", "isa"), new PartSlot("slot.isa.2", "isa"), new PartSlot("slot.isa.3", "isa"), new PartSlot("slot.isa.4", "isa"), new PartSlot("slot.isa.5", "isa"), new PartSlot("slot.isa.6", "isa")],
            board.Slots);
        var card = TestParts.Catalogue.Find("base/graphics-card/vga16").Value;
        Assert.Equal(("VGA card", "isa", ShippedCardPrice), (card.Name, card.Fits, card.Price));
        Assert.Equal("vga", card.TextFacts[PartKinds.CardKindFact]);
        var shipped = TestParts.Catalogue.Find("base/case/at-desktop").Value;
        Assert.Null(shipped.Fits);
        Assert.Equal(ShippedNoiseReduction, shipped.Facts[PartKinds.NoiseReductionDb]);
        Assert.Equal(
            [
                new PartSlot("slot.motherboard", "motherboard"),
                new PartSlot("slot.power_supply", "power-supply"),
                new PartSlot("slot.bay_525_upper", "drive-5.25"),
                new PartSlot("slot.bay_525_lower", "drive-5.25"),
                new PartSlot("slot.bay_35", "drive-3.5"),
            ],
            shipped.Slots);
        Assert.Null(TestParts.Catalogue.Find(ShippedFanId).Value.Price);
        Assert.Empty(TestParts.Catalogue.Find(ShippedFanId).Value.TextFacts);
    }

    [Theory]
    [InlineData("{ \"name\": \"Card\", \"fits\": \"isa\", \"cardKind\": \"vga\", \"price\": 0 }", "'price' must be more than 0")]
    [InlineData("{ \"name\": \"Card\", \"fits\": \"isa\", \"cardKind\": \"vga\", \"price\": 9.5 }", "'price' must be a whole number")]
    [InlineData("{ \"name\": \"Card\", \"fits\": \"isa\" }", "missing 'cardKind'")]
    [InlineData("{ \"name\": \"Card\", \"fits\": \"isa\", \"cardKind\": \"sound\" }", "'cardKind' names 'sound', which is not a card the game knows")]
    [InlineData("{ \"name\": \"Card\", \"cardKind\": \"vga\" }", "missing 'fits'")]
    public void Every_mistake_in_a_graphics_card_is_refused_with_the_part_id_first_and_the_fact_named(string text, string expected)
    {
        var result = OfCard(text).Find(CardId);
        Assert.StartsWith(CardId + ": ", result.Error, StringComparison.Ordinal);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("{ \"name\": \"Case\" }", "missing 'noiseReductionDb'")]
    [InlineData("{ \"name\": \"Case\", \"noiseReductionDb\": -1 }", "'noiseReductionDb' must be a number, 0 or more")]
    [InlineData("{ \"name\": \"Case\", \"noiseReductionDb\": 1, \"fits\": 7 }", "'fits' must be a text")]
    public void Every_mistake_in_a_case_is_refused_with_the_part_id_first_and_the_fact_named(string text, string expected)
    {
        var result = OfCase(text).Find(CaseId);
        Assert.StartsWith(CaseId + ": ", result.Error, StringComparison.Ordinal);
        Assert.Contains(expected, result.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void A_case_may_say_what_it_fits_and_has_no_slots_when_it_lists_none()
    {
        var part = OfCase("{ \"name\": \"Case\", \"noiseReductionDb\": 1, \"fits\": \"rack\" }").Find(CaseId).Value;
        Assert.Equal("rack", part.Fits);
        Assert.Empty(part.Slots);
    }

    [Fact]
    public void The_fixture_cards_and_cases_with_a_mistake_are_refused()
    {
        Assert.Contains("'price' must be more than 0", TestParts.Catalogue.Find("test/graphics-card/price-zero").Error, StringComparison.Ordinal);
        Assert.Contains("missing 'noiseReductionDb'", TestParts.Catalogue.Find("test/case/noise-missing").Error, StringComparison.Ordinal);
        Assert.Null(TestParts.Catalogue.Find("test/graphics-card/price-missing").Value.Price);
    }

    [Fact]
    public void Every_shipped_part_folder_has_a_part_file_that_loads_and_a_model()
    {
        var library = PartLibrary.FromFolders([TestParts.Shipped]);
        Assert.NotEmpty(library.Ids);
        foreach (var id in library.Ids)
        {
            var folder = Path.Combine(TestParts.Shipped, id);
            Assert.True(library.Catalogue.Find(id).IsValid, id);
            Assert.True(File.Exists(Path.Combine(folder, PartLibrary.ModelFile)), id + " has no model.glb");
            Assert.True(File.Exists(Path.Combine(folder, "build.py")), id + " has no build.py");
        }
    }

    [Fact]
    public void Null_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => new PartCatalogue(null!));
        Assert.Throws<ArgumentNullException>(() => TestParts.Catalogue.Find(null!));
    }
}
