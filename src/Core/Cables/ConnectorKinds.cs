namespace PcShop.Core.Cables;

/// <summary>The kinds of connector the shipped parts have, as their <c>part.json</c> and <c>data/cables.json</c> name them. A plug goes only in a connector of its own kind.</summary>
public static class ConnectorKinds
{
    /// <summary>The motherboard's P8 power connector.</summary>
    public const string P8 = "p8";

    /// <summary>The motherboard's P9 power connector.</summary>
    public const string P9 = "p9";

    /// <summary>A drive's power connector, and the supply's outlet for it.</summary>
    public const string DrivePower = "drive-power";

    /// <summary>The floppy ribbon's connector, on the controller card and on a floppy drive.</summary>
    public const string FloppyRibbon = "floppy-ribbon";

    /// <summary>The hard disk ribbon's connector, on the controller card and on a hard disk.</summary>
    public const string DiskRibbon = "disk-ribbon";
}
