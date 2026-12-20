using System.Collections.Generic;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Jobs;
using PcShop.Core.Parts;
using PcShop.Domain.Parts;

namespace PcShop.Core.Tests;

/// <summary>Where the slot's card is, as a test asks it: the card is the slot's, the screw the chassis's.</summary>
internal enum SlotState
{
    /// <summary>No card.</summary>
    Empty,

    /// <summary>A card, its bracket screw out.</summary>
    Seated,

    /// <summary>A card, screwed in.</summary>
    Fitted,
}

/// <summary>Builds machines and works their chassis for the suites, so that a change to the machine's parts is made in one place.</summary>
internal static class TestMachines
{
    /// <summary>The disk of the shipped machine, in megabytes.</summary>
    public const int ShippedDiskMegabytes = 40;

    /// <summary>The id of the shipped machine's fan.</summary>
    public const string ShippedFanId = "base/fan/f80";

    /// <summary>How many screws hold the shipped chassis's cover.</summary>
    public const int ShippedCoverScrews = 5;

    /// <summary>The connector the shipped card is on.</summary>
    public const string CardConnector = "slot.isa.1";

    // Any travel does: the rules only ask whether the cover is off.
    private const double CoverTravel = 0.4;

    private const double Hold = ScrewState.DefaultHoldSeconds;

    /// <summary>The shipped machine's drives: one hard disk.</summary>
    public static IReadOnlyList<HardDisk> OneDisk { get; } = [new HardDisk(ShippedDiskMegabytes)];

    /// <summary>A closed chassis with every screw in, the card's bracket screw among them, switched off, with a supply that has its cable in or not.</summary>
    public static Chassis.Chassis ClosedChassis(bool fanWorks = true, bool pluggedIn = true)
    {
        var chassis = new Chassis.Chassis(CoverTravel, ShippedCoverScrews, Hold, new PowerSupply(ShippedFanId, fanWorks, pluggedIn));
        chassis.AddBracketScrew(CardConnector);
        return chassis;
    }

    /// <summary>A machine with <paramref name="fitted"/> screwed in, one hard disk, a power supply whose fan works or not, plugged in or not, and <paramref name="startUpSeconds"/> to start up.</summary>
    public static Machine Of(Card fitted, bool fanWorks = true, double startUpSeconds = 0, bool pluggedIn = true) =>
        new(ClosedChassis(fanWorks, pluggedIn), fitted, CardConnector, OneDisk, startUpSeconds);

    /// <summary>A shop whose chassis is the shipped one.</summary>
    public static Shop Open(ShopData data) => Shop.Open(data, CoverTravel, ShippedCoverScrews, Hold);

    /// <summary>Takes every cover screw out and slides the cover off.</summary>
    public static void OpenChassis(this Machine machine)
    {
        foreach (var screw in machine.Chassis.CoverScrews)
        {
            screw.Hold(Hold);
        }

        machine.Chassis.DragCover(machine.Chassis.Cover.Travel);
    }

    /// <summary>Slides the cover back on and does every cover screw up.</summary>
    public static void CloseChassis(this Machine machine)
    {
        machine.Chassis.DragCover(-machine.Chassis.Cover.Travel);
        foreach (var screw in machine.Chassis.CoverScrews)
        {
            screw.Refit(Hold);
        }
    }

    /// <summary>Opens the chassis and takes the card's bracket screw out.</summary>
    public static void Unscrew(this Machine machine)
    {
        machine.OpenChassis();
        machine.Chassis.BracketScrew(machine.CardConnector).Hold(Hold);
    }

    /// <summary>Does the card's bracket screw up.</summary>
    public static void Screw(this Machine machine) => machine.Chassis.BracketScrew(machine.CardConnector).Refit(Hold);

    /// <summary>The card in the slot, or null.</summary>
    public static IIsaCard? SlotCard(this Machine machine) => machine.CardIn(machine.CardConnector);

    /// <summary>Where the slot's card is.</summary>
    public static SlotState SlotState(this Machine machine) =>
        machine.SlotCard() is null ? Tests.SlotState.Empty :
        machine.Chassis.Secure(machine.CardConnector) is null ? Tests.SlotState.Fitted : Tests.SlotState.Seated;
}

/// <summary>How a chassis stands at a hand back, for facts a test sets by hand.</summary>
/// <param name="CoverClosed">True when the cover is on.</param>
/// <param name="ScrewsIn">How many cover screws are in.</param>
internal readonly record struct Closure(bool CoverClosed, int ScrewsIn);
