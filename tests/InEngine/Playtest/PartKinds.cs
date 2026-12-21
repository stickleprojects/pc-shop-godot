using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Chassis;
using CoreChassis = PcShop.Core.Chassis.Chassis;
using PcShop.Domain.Chassis;
using PcShop.Tests.Support;

namespace PcShop.Tests.Playtest;

/// <summary>
/// One kind of part the player takes out and refits, as the playtest suite plays it: where it sits, its model, the node of its model a hand takes hold of, whether it is a large part (a longer pull),
/// the slot point it goes back to (empty for the desk), what has to come out before it can, and the sockets it is let go over to be refused.
/// </summary>
/// <param name="Name">What the player calls it, named in a failure.</param>
/// <param name="Place">Where it is fitted.</param>
/// <param name="Model">Its model's part id.</param>
/// <param name="Body">The name of the node of its model that a press lands on.</param>
/// <param name="Large">True for the board and the case, which lift with a longer pull.</param>
/// <param name="RightSlot">The slot point it is dropped over to be fitted; empty for the case, which goes back over the desk.</param>
/// <param name="Before">What has to be taken out first, in the order the machine allows.</param>
/// <param name="Wrong">The slot points of another kind (or one that is taken) it is let go over, each to be refused.</param>
public sealed record PartKind(string Name, Place Place, string Model, string Body, bool Large, string RightSlot, IReadOnlyList<Place> Before, IReadOnlyList<string> Wrong)
{
    private const string Memory = "slot.memory.1";
    private const string Processor = "slot.cpu";
    private const string Fan = "slot.fan";
    private const string FreeConnector = "slot.isa.2";
    private const string FloppyBay = "slot.bay_35";
    private const string CageBay = "slot.bay_525_upper";
    private const string DiskSlot = "slot.drive_35";

    /// <summary>The graphics card.</summary>
    public static readonly Place GraphicsPlace = CoreChassis.IsaPlace(ChassisStates.CardConnector);

    /// <summary>The drive controller card.</summary>
    public static readonly Place ControllerPlace = CoreChassis.IsaPlace(ChassisStates.ControllerConnector);

    /// <summary>The drive cage, with the disk in it.</summary>
    public static readonly Place CagePlace = new("drive-5.25", CageBay);

    /// <summary>The hard disk, in the cage.</summary>
    public static readonly Place DiskPlace = new("drive-3.5", DiskSlot, CageBay);

    /// <summary>The floppy drive.</summary>
    public static readonly Place FloppyPlace = new("drive-3.5", FloppyBay);

    /// <summary>What comes out before the board, in the order the machine allows.</summary>
    public static readonly Place[] BeforeTheBoard = [GraphicsPlace, ControllerPlace, DiskPlace, CagePlace, FloppyPlace, CoreChassis.SupplyPlace];

    /// <summary>The kind of part fitted at <paramref name="place"/>.</summary>
    public static PartKind At(Place place) => All.First(kind => kind.Place == place);

    /// <summary>Every kind of part, in the order the machine allows them out.</summary>
    public static readonly IReadOnlyList<PartKind> All =
    [
        new("graphics card", GraphicsPlace, "base/graphics-card/vga16", "vga_card", false, ChassisStates.CardConnector, [], [Memory, Processor, Fan, FloppyBay, ChassisStates.ControllerConnector]),
        new("drive controller card", ControllerPlace, "base/drive-controller/dc16", "drive_controller_card", false, ChassisStates.ControllerConnector, [], [Memory, Processor, Fan, CageBay, ChassisStates.CardConnector]),
        new("hard disk", DiskPlace, "base/hard-disk/hd40", "hard_disk", false, DiskSlot, [], [Memory, Processor, Fan, FreeConnector, FloppyBay]),
        new("floppy drive", FloppyPlace, "base/floppy-drive/fd35", "floppy_drive", false, FloppyBay, [], [Memory, Processor, Fan, FreeConnector, CageBay]),
        new("drive cage with its disk", CagePlace, "base/drive-cage/cage525", "drive_cage", false, CageBay, [], [Memory, Processor, Fan, FreeConnector, FloppyBay]),
        new("power supply", CoreChassis.SupplyPlace, "base/power-supply/abc1", "power_supply", false, "slot.power_supply", [], [Memory, Processor, FreeConnector, FloppyBay, CageBay]),
        new("motherboard", CoreChassis.BoardPlace, "base/motherboard/mb386", "motherboard", true, "slot.motherboard", BeforeTheBoard, [FloppyBay, CageBay, "slot.power_supply"]),
        new("case", CoreChassis.DeskPlace, "base/case/at-desktop", "case_at_desktop", true, string.Empty, [.. BeforeTheBoard, CoreChassis.BoardPlace], [FloppyBay, "slot.motherboard"]),
    ];
}
