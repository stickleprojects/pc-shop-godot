using System;
using PcShop.Core.Chassis;

namespace PcShop.Core.Boot;

/// <summary>The colour of the monitor's light. There is no dark value: the light is never off (R2).</summary>
public enum MonitorLight
{
    /// <summary>The monitor has no picture.</summary>
    Amber,

    /// <summary>The monitor has a picture.</summary>
    Green,
}

/// <summary>What the machine's power state looks and sounds like (R2): the case LED, the fan's whirr and the monitor's light.</summary>
/// <param name="CaseLedLit">True while the power is on.</param>
/// <param name="FanWhirrs">True while the power is on and the fan works.</param>
/// <param name="MonitorLight">Green while the monitor has a picture, else amber.</param>
public sealed record PowerSigns(bool CaseLedLit, bool FanWhirrs, MonitorLight MonitorLight)
{
    /// <summary>The signs for <paramref name="machine"/> as it is now.</summary>
    public static PowerSigns Of(Machine machine)
    {
        ArgumentNullException.ThrowIfNull(machine);
        return new PowerSigns(
            machine.IsPoweredOn,
            machine.IsPoweredOn && machine.PowerSupply is { FanWorks: true },
            machine.HasPicture ? MonitorLight.Green : MonitorLight.Amber);
    }
}
