using System.Collections.Generic;
using PcShop.Core.Boot;
using PcShop.Core.Chassis;
using PcShop.Core.Parts;

namespace PcShop.Core.Tests;

/// <summary>Builds machines for the suites, so that a change to the machine's parts is made in one place.</summary>
internal static class TestMachines
{
    /// <summary>The disk of the shipped machine, in megabytes.</summary>
    public const int ShippedDiskMegabytes = 40;

    /// <summary>The id of the shipped machine's fan.</summary>
    public const string ShippedFanId = "base/fan/f80";

    /// <summary>The shipped machine's drives: one hard disk.</summary>
    public static IReadOnlyList<HardDisk> OneDisk { get; } = [new HardDisk(ShippedDiskMegabytes)];

    /// <summary>A machine with <paramref name="fitted"/> screwed in, one hard disk, a power supply whose fan works or not, and <paramref name="startUpSeconds"/> to start up.</summary>
    public static Machine Of(Card fitted, bool fanWorks = true, double startUpSeconds = 0) =>
        new(new PowerSupply(ShippedFanId, fanWorks), fitted, OneDisk, startUpSeconds);
}
