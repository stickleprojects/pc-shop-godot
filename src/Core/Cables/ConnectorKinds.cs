namespace PcShop.Core.Cables;

/// <summary>The kinds of connector the shipped parts have, as their <c>part.json</c> and <c>data/cables.json</c> name them. A plug goes only in a connector of its own kind.</summary>
public static class ConnectorKinds
{
    /// <summary>The motherboard's P8 power connector.</summary>
    public const string P8 = "p8";

    /// <summary>The motherboard's P9 power connector.</summary>
    public const string P9 = "p9";

    /// <summary>The supply's outlet for a drive power lead: the lead's source end fits it.</summary>
    public const string DrivePower = "drive-power";

    /// <summary>A hard disk's power connector, the large Molex kind (Kieron, 21 Dec 2026: "split them into separate kinds").</summary>
    public const string DrivePowerMolex = "drive-power-molex";

    /// <summary>A floppy drive's power connector, the small Berg kind.</summary>
    public const string DrivePowerBerg = "drive-power-berg";

    /// <summary>The floppy ribbon's connector, on the controller card and on a floppy drive.</summary>
    public const string FloppyRibbon = "floppy-ribbon";

    /// <summary>The hard disk ribbon's connector, on the controller card and on a hard disk.</summary>
    public const string DiskRibbon = "disk-ribbon";
}
