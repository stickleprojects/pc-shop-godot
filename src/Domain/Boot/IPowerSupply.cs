namespace PcShop.Domain.Boot;

/// <summary>
/// The power supply as the rules see it (change 0032): it owns the mains inlet, and supplies the machine when the mains cable is in it. Nothing stores that a part is
/// powered: <see cref="HasPower"/> is worked out when asked.
/// </summary>
public interface IPowerSupply
{
    /// <summary>True while the mains cable is in the inlet.</summary>
    bool IsPluggedIn { get; }

    /// <summary>True while the supply has mains to supply the machine from. The chassis's switch decides whether it does.</summary>
    bool HasPower { get; }

    /// <summary>Puts the mains cable in. Already in: nothing changes.</summary>
    void PlugIn();

    /// <summary>Pulls the mains cable out. Already out: nothing changes.</summary>
    void Unplug();
}
