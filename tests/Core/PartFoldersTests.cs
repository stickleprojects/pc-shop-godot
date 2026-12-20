using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using Xunit;

namespace PcShop.Core.Tests;

/// <summary>Finding a part among several parts folders: one holds it, none does, or two do and that is an error that names the part.</summary>
public class PartFoldersTests
{
    private const string Id = "test/fan/f1";
    private const string Shipped = "res://assets/parts";
    private const string Extra = "res://Fixtures/parts";

    private static ModelDataResult<string?> Find(IEnumerable<string> roots, params string[] holding) => PartFolders.Find(Id, roots, folder => holding.Contains(folder));

    [Fact]
    public void The_folder_that_holds_the_part_is_its_root_and_its_id()
    {
        Assert.Equal($"{Extra}/{Id}", Find([Shipped, Extra], $"{Extra}/{Id}").Value);
    }

    [Fact]
    public void No_folder_holding_it_is_no_folder_and_not_an_error()
    {
        var found = Find([Shipped, Extra]);
        Assert.True(found.IsValid);
        Assert.Null(found.Value);
    }

    [Fact]
    public void A_part_in_two_folders_is_an_error_that_names_the_part_and_both()
    {
        var found = Find([Shipped, Extra], $"{Shipped}/{Id}", $"{Extra}/{Id}");
        Assert.False(found.IsValid);
        Assert.StartsWith($"{Id}:", found.Error, StringComparison.Ordinal);
        Assert.Contains($"{Shipped}/{Id}", found.Error, StringComparison.Ordinal);
        Assert.Contains($"{Extra}/{Id}", found.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void The_same_folder_listed_twice_is_one_folder()
    {
        Assert.Equal($"{Shipped}/{Id}", Find([Shipped, Shipped + "/"], $"{Shipped}/{Id}").Value);
    }

    [Fact]
    public void Nothing_missing_is_accepted()
    {
        Assert.Throws<ArgumentNullException>(() => PartFolders.Find(null!, [], _ => true));
        Assert.Throws<ArgumentNullException>(() => PartFolders.Find(Id, null!, _ => true));
        Assert.Throws<ArgumentNullException>(() => PartFolders.Find(Id, [], null!));
    }

    private const int IdParts = 3;

    // A case always has a slot for the motherboard and one for the power supply; the rest are bays.
    private const int SlotsBesidesBays = 2;

    // AC1: the six kinds, each part at <library>/<kind>/<model>.
    private static readonly string[] SixKinds = ["fan", "power-supply", "motherboard", "hard-disk", "case", "graphics-card"];

    private static readonly string[] ShippedIds =
    [
        "base/case/at-desktop", "base/fan/f80", "base/graphics-card/vga16", "base/hard-disk/hd40", "base/motherboard/mb386", "base/power-supply/abc1",
    ];

    [Fact]
    public void The_shipped_library_has_all_six_kinds_each_at_library_kind_model_depth()
    {
        var library = LibraryChecks.Libraries["base"];
        var ids = LibraryChecks.PartIds(library);
        Assert.All(ShippedIds, id => Assert.Contains(id, ids)); // the six are there; a library may hold more parts of each kind
        Assert.All(SixKinds, kind => Assert.Contains(kind, ids.Select(PartId.KindOf)));
        Assert.All(ids, id => Assert.Equal(IdParts, id.Split(PartId.Separator).Length));
        Assert.All(ids, id => Assert.Equal("base", id.Split(PartId.Separator)[0]));
        Assert.All(ids, id => Assert.Null(PartId.Problem(id)));
    }

    // AC7: each part's slots by name and kind, written out; every part but the case says what it fits.
    [Fact]
    public void The_case_the_power_supply_and_the_motherboard_have_the_slots_the_data_says_by_name_and_kind()
    {
        var parts = TestParts.Catalogue;
        Assert.Equal(
            [("slot.motherboard", "motherboard"), ("slot.power_supply", "power-supply"), ("slot.bay_525_upper", "drive-5.25"), ("slot.bay_525_lower", "drive-5.25"), ("slot.bay_35", "drive-3.5")],
            parts.Find("base/case/at-desktop").Value.Slots.Select(slot => (slot.Point, slot.Takes)));
        Assert.Equal([("slot.fan", "fan")], parts.Find("base/power-supply/abc1").Value.Slots.Select(slot => (slot.Point, slot.Takes)));
        Assert.Equal(
            [("slot.cpu", "cpu-socket"), ("slot.memory.1", "memory-30pin"), ("slot.memory.2", "memory-30pin"), ("slot.memory.3", "memory-30pin"), ("slot.memory.4", "memory-30pin"),
                ("slot.isa.1", "isa"), ("slot.isa.2", "isa"), ("slot.isa.3", "isa"), ("slot.isa.4", "isa"), ("slot.isa.5", "isa"), ("slot.isa.6", "isa")],
            parts.Find("base/motherboard/mb386").Value.Slots.Select(slot => (slot.Point, slot.Takes)));
        foreach (var id in ShippedIds.Where(id => PartId.KindOf(id) != "case"))
        {
            Assert.False(string.IsNullOrEmpty(parts.Find(id).Value.Fits), id + " does not say what it fits");
        }
    }

    // The "any library" row: the same checks on base and on the test library, and on a library that is broken on purpose.
    [Theory]
    [MemberData(nameof(LibraryNames))]
    public void Each_library_has_its_parts_in_folders_with_their_files_and_loading_data(string name)
    {
        Assert.Empty(LibraryChecks.FolderProblems(LibraryChecks.Libraries[name]));
        Assert.NotEmpty(LibraryChecks.PartIds(LibraryChecks.Libraries[name]));
    }

    public static IEnumerable<object[]> LibraryNames => LibraryChecks.Names;

    [Fact]
    public void A_broken_library_fails_with_an_error_that_names_each_part()
    {
        using var broken = BrokenLibrary.Make();
        var problems = LibraryChecks.FolderProblems(broken.Folder);
        Assert.Contains("broken/fan/no-build: the folder has no build.py", problems);
        Assert.Contains(problems, p => p.StartsWith("broken/fan/no-data: ", StringComparison.Ordinal) && p.Contains("part.json", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("broken/fan/bad-data: ", StringComparison.Ordinal) && p.Contains("volumeDb", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.StartsWith("broken/fan/too-deep/extra: ", StringComparison.Ordinal));
        Assert.DoesNotContain(problems, p => p.StartsWith("broken/fan/sound: ", StringComparison.Ordinal));
    }

    // AC9: how many slots a case has is its own data: one bay or ten, both load into a job and take a drive in the bay they name.
    [Theory]
    [InlineData("test/case/one-bay", 1)]
    [InlineData("test/case/ten-bays", 10)]
    public void A_case_with_one_bay_and_a_case_with_ten_both_load(string caseId, int bays)
    {
        var slots = Enumerable.Range(1, bays).Select(n => $"{{ \"point\": \"slot.drive_{n}\", \"takes\": \"drive-5.25\" }}").ToList();
        var caseText = $"{{ \"name\": \"Case\", \"noiseReductionDb\": 4.5, \"slots\": [{{ \"point\": \"slot.motherboard\", \"takes\": \"motherboard\" }}, {{ \"point\": \"slot.power_supply\", \"takes\": \"power-supply\" }}, {string.Join(", ", slots)}] }}";
        var catalogue = new PartCatalogue(id => id == caseId ? caseText : TestParts.Read(id));
        Assert.Equal(bays + SlotsBesidesBays, catalogue.Find(caseId).Value.Slots.Count);

        var job = ShopTests.ShippedText()
            .Replace(", \"slot.bay_35\": { \"part\": \"base/floppy-drive/fd35\" }", string.Empty, StringComparison.Ordinal)
            .Replace("base/case/at-desktop", caseId, StringComparison.Ordinal)
            .Replace("slot.bay_525_upper", $"slot.drive_{bays}", StringComparison.Ordinal);
        var data = ShopData.Parse(job, catalogue);
        Assert.True(data.IsValid, data.Error);
        Assert.Equal(caseId, data.Value.Parts.Build.Part.Id);
        Assert.Contains(data.Value.Parts.Build.Parts, fitted => fitted.Slot == $"slot.drive_{bays}" && fitted.Part.Id == "base/drive-cage/cage525" && fitted.Parts.Any(disk => disk.Part.Id == "base/hard-disk/hd40"));
    }

    // AC20: nothing a player sees or a library names is a real brand or a real model number. The list is kept here, with the makers of the period.
    private static readonly string[] RealNames =
    [
        "IBM", "Compaq", "Dell", "Seagate", "Conner", "Western Digital", "Paradise", "Tseng", "ATI", "Cirrus", "Quantum", "Maxtor", "Intel", "AMD", "Cyrix",
        "Award", "AMI", "Phoenix", "Microsoft", "Apple", "Commodore", "Atari", "Amstrad", "Packard Bell", "Gateway", "Toshiba", "Fujitsu", "Samsung", "Creative",
        "Sound Blaster", "Adaptec", "Matrox", "S3", "Trident", "Oak", "Realtek", "3Com", "Kingston", "Micronics", "Zenith", "Tandy", "Olivetti", "Epson", "Hercules",
        "Miniscribe", "Rodime", "Kalok", "Syquest", "Iomega", "Sony", "Panasonic", "Philips", "NEC", "Hitachi", "Nvidia", "3dfx", "Voodoo", "Pentium", "Celeron",
        "80386", "80486", "i386", "i486", "CP3044", "CP-3044", "CP344", "ST-225", "ST225", "ST-251", "ST251", "ST-412", "ST412", "5170", "5150", "PS/2", "Tandon",
    ];

    private static bool IsRealName(string text) =>
        RealNames.Any(real => Regex.IsMatch(text, $@"(?<![A-Za-z0-9]){Regex.Escape(real)}(?![A-Za-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant));

    [Theory]
    [InlineData("Seagate ST-225", true)]
    [InlineData("Dell case", true)]
    [InlineData("the ibm board", true)]
    [InlineData("Western Digital VGA", true)]
    [InlineData("Conner CP3044", true)]
    [InlineData("base/hard-disk/st-225", true)]
    [InlineData("Gold fan", false)]
    [InlineData("Power supply fan", false)]
    [InlineData("base/graphics-card/vga16", false)]
    [InlineData("Ibmx", false)]
    public void The_brand_check_finds_real_names_as_words_and_not_inside_other_words(string text, bool real)
    {
        Assert.Equal(real, IsRealName(text));
    }

    [Theory]
    [MemberData(nameof(LibraryNames))]
    public void No_part_name_part_id_or_model_label_in_a_library_is_a_real_brand_or_model(string name)
    {
        var library = LibraryChecks.Libraries[name];
        var catalogue = LibraryChecks.CatalogueOf(library);
        var seen = new List<string>();
        foreach (var id in LibraryChecks.PartIds(library))
        {
            seen.Add(id);
            seen.Add(catalogue.Find(id).Value.Name);
            using var model = GlbModel.OpenFile(Path.Combine(Path.GetDirectoryName(library)!, id.Replace(PartId.Separator, Path.DirectorySeparatorChar), "model.glb"));
            seen.AddRange(model.Labels());
        }

        Assert.NotEmpty(seen);
        Assert.DoesNotContain(seen, IsRealName);
    }

    [Fact]
    public void No_prop_name_or_label_is_a_real_brand_or_model()
    {
        var props = Path.Combine(ShopTests.RepoRoot(), "src", "Game", "assets", "props");
        var seen = new List<string>();
        foreach (var folder in Directory.GetDirectories(props))
        {
            seen.Add(Path.GetFileName(folder));
            using var model = GlbModel.OpenFile(Path.Combine(folder, "model.glb"));
            seen.AddRange(model.Labels());
        }

        Assert.Equal(["bench", "monitor", "parts-box", "power-cable", "screw"], Directory.GetDirectories(props).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.DoesNotContain(seen, IsRealName);
    }

    // AC2 and AC27 of change 0026: each part folder of the shipped library has the part's data, its drawing, its model and a README that names a source for its sizes.
    // The parts whose README also lists what makes them recognisable are the ones the stereotype check has been run on so far; the list grows with the milestones.
    private static readonly string[] WithStereotype =
        ["drive-cage/cage525", "hard-disk/hd40", "motherboard/mb386", "cpu/c386", "memory/simm1m", "floppy-drive/fd35", "drive-controller/dc16", "power-supply/abc1"];

    private const int FeaturesAtLeast = 5;

    private static IEnumerable<string> BaseFolders() =>
        Directory.GetDirectories(Path.Combine(TestParts.Shipped, "base")).SelectMany(Directory.GetDirectories).Order(StringComparer.Ordinal);

    [Fact]
    public void Every_shipped_part_folder_has_its_data_drawing_model_and_a_readme_that_names_a_source_for_its_sizes()
    {
        var folders = BaseFolders().ToList();
        Assert.Contains(folders, folder => folder.EndsWith("cpu/c386", StringComparison.Ordinal));
        foreach (var folder in folders)
        {
            foreach (var file in new[] { "part.json", "build.py", "model.glb", "README.md" })
            {
                Assert.True(File.Exists(Path.Combine(folder, file)), $"{folder} has no {file}");
            }

            var readme = File.ReadAllText(Path.Combine(folder, "README.md"));
            Assert.Contains("## Sizes (source)", readme, StringComparison.Ordinal);
            Assert.Contains("https://", readme, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void The_readme_of_every_part_the_stereotype_check_has_run_on_lists_its_recognisable_features_with_a_source()
    {
        foreach (var part in WithStereotype)
        {
            var readme = File.ReadAllText(Path.Combine(TestParts.Shipped, "base", part.Replace('/', Path.DirectorySeparatorChar), "README.md"));
            var at = readme.IndexOf("## What makes it recognisable", StringComparison.Ordinal);
            Assert.True(at >= 0, $"{part}: its README has no features list");
            var section = readme[at..];
            Assert.Contains("source:", section, StringComparison.Ordinal);
            Assert.True(Regex.Count(section, @"^\d+\. ", RegexOptions.Multiline) >= FeaturesAtLeast, $"{part}: its README lists fewer than {FeaturesAtLeast} features");
        }
    }
}
