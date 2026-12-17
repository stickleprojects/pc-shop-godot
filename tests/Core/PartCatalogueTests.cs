using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace PcShop.Core.Tests;

public class PartCatalogueTests
{
    private const string DiskId = "test/hard-disk/d1";
    private const string ShippedDiskId = "base/hard-disk/hd40";
    private const int ShippedMegabytes = 40; // today's disk, written out here and not read from the file (0019 AC3)

    private static PartCatalogue Of(string text) => new(id => id == DiskId ? text : null);

    private static string Disk(string facts = "\"megabytes\": 40") => $"{{ \"name\": \"Disk\", \"fits\": \"drive-5.25\", {facts} }}";

    [Fact]
    public void The_shipped_hard_disk_has_its_name_its_fit_and_its_size()
    {
        var part = TestParts.Catalogue.Find(ShippedDiskId).Value;
        Assert.Equal(ShippedDiskId, part.Id);
        Assert.Equal("hard-disk", part.Kind);
        Assert.Equal("Hard disk", part.Name);
        Assert.Equal("drive-5.25", part.Fits);
        Assert.Equal(ShippedMegabytes, part.Facts[PartKinds.Megabytes]);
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

    [Fact]
    public void The_fixture_parts_with_a_bad_size_are_refused()
    {
        Assert.Contains("'megabytes' must be more than 0", TestParts.Catalogue.Find("test/hard-disk/mb-zero").Error, StringComparison.Ordinal);
        Assert.Contains("missing 'megabytes'", TestParts.Catalogue.Find("test/hard-disk/mb-missing").Error, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_shipped_part_folder_has_a_part_file_that_loads_and_a_model()
    {
        var any = false;
        foreach (var file in Directory.EnumerateFiles(TestParts.Shipped, "part.json", SearchOption.AllDirectories))
        {
            any = true;
            var folder = Path.GetDirectoryName(file)!;
            var id = Path.GetRelativePath(TestParts.Shipped, folder).Replace(Path.DirectorySeparatorChar, PartId.Separator);
            Assert.True(TestParts.Catalogue.Find(id).IsValid, id);
            Assert.True(File.Exists(Path.Combine(folder, "model.glb")), id + " has no model.glb");
            Assert.True(File.Exists(Path.Combine(folder, "build.py")), id + " has no build.py");
        }

        Assert.True(any);
    }

    [Fact]
    public void Null_is_a_programming_error()
    {
        Assert.Throws<ArgumentNullException>(() => new PartCatalogue(null!));
        Assert.Throws<ArgumentNullException>(() => TestParts.Catalogue.Find(null!));
    }
}
