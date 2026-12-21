using System.Collections.Generic;
using System.IO;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Chassis;
using PcShop.Core.Config;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Cables;

namespace PcShop.Core.Tests;

/// <summary>The shipped cable data, and machines built from it at a hint level with cables, for the cable suites.</summary>
internal static class CableTestData
{
    /// <summary>A hint level below the shipped threshold: the machine has cables.</summary>
    public const int CableLevel = 1;

    // Any travel does: the rules only ask whether the cover is off; the shipped chassis has five cover screws.
    private const double CoverTravel = 0.4;
    private const int CoverScrews = 5;

    // A drive power lead for one drive: the source end and one plug.
    private const int PlugsOfALeadForOneDrive = 2;

    /// <summary>The shipped types of cable.</summary>
    public static IReadOnlyList<CableType> Types => CablesConfig.Parse(Data(CablesConfig.FileName)).Value;

    /// <summary>The shipped cable settings: the default hint level, with no cables.</summary>
    public static CableSettings Shipped => CableSettings.Parse(Data(CableSettings.FileName)).Value;

    /// <summary>The shipped types, with the settings at <paramref name="level"/>.</summary>
    public static Cabling At(int level) => new(Shipped, Types, level);

    /// <summary>The first job with its card working (so that the checks reach the drives), the machine with cables at the cable level and the cables named in <paramref name="loose"/> arriving unplugged.</summary>
    public static Shop Wired(params string[] loose) => Open(CableLevel, loose);

    /// <summary>The first job with its card working, opened at the hint level <paramref name="level"/>.</summary>
    public static Shop Open(int level, params string[] loose) => Open(At(level), loose);

    /// <summary>The first job, wired with a drive power lead for each drive (a Molex one for the hard disk, a Berg one for the floppy, each of two plugs) in place of the shipped one lead of three.</summary>
    public static Shop WiredWithTwoLeads(params string[] loose) => Open(new Cabling(Shipped, [.. Types.SelectMany(TwoLeadsOf)], CableLevel), loose);

    private static IEnumerable<CableType> TwoLeadsOf(CableType type) => type.Id != "drive-power"
        ? [type]
        : [type with { Plugs = PlugsOfALeadForOneDrive, FarPlugKinds = [type.FarKinds[0]] }, type with { Id = "drive-power-floppy", Name = "Floppy power lead", Plugs = PlugsOfALeadForOneDrive, FarPlugKinds = [type.FarKinds[^1]] }];

    /// <summary>The first job with its card working, opened with <paramref name="cabling"/>.</summary>
    public static Shop Open(Cabling cabling, params string[] loose) => Open(cabling, deadCard: false, loose);

    /// <summary>The first job as it ships, with its seeded dead card when <paramref name="deadCard"/> (the job to fix), or with the card working, opened with <paramref name="cabling"/>.</summary>
    public static Shop Open(Cabling cabling, bool deadCard, params string[] loose)
    {
        var text = ShopTests.ShippedText();
        if (!deadCard)
        {
            text = text.Replace("\"faults\": [\"dead-card\"]", "\"faults\": []", System.StringComparison.Ordinal);
        }

        if (loose.Length > 0)
        {
            text = text.Replace("\"mainsPluggedIn\": true,", $"\"mainsPluggedIn\": true, \"unplugged\": [{string.Join(", ", loose.Select(id => $"\"{id}\""))}],", System.StringComparison.Ordinal);
        }

        var data = ShopData.Parse(text, TestParts.Catalogue).Value;
        return Shop.Open(data, CoverTravel, CoverScrews, ScrewState.DefaultHoldSeconds, cabling);
    }

    /// <summary>The cable with the id <paramref name="id"/> in the machine.</summary>
    public static Cable CableOf(this Machine machine, string id) => machine.Chassis.Cables.Single(cable => cable.Id == id);

    /// <summary>The machine's hard disk, the only one.</summary>
    public static HardDisk Disk(this Machine machine) => machine.Chassis.HardDisks.Single();

    /// <summary>The machine's floppy drive, the only one.</summary>
    public static FloppyDrive Floppy(this Machine machine) => machine.Chassis.FloppyDrives.Single();

    /// <summary>The controller card, which is on the board's third connector.</summary>
    public static DriveControllerCard Controller(this Machine machine) => (DriveControllerCard)machine.Board().CardIn("slot.isa.3")!;

    public static string Data(string file) => File.ReadAllText(Path.Combine(ShopTests.RepoRoot(), "src", "Game", "data", file));
}
