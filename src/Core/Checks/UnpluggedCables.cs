using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Core.Cables;
using PcShop.Core.Jobs;

namespace PcShop.Core.Checks;

/// <summary>
/// The machine check's finding about a job's cables (change 0038, R10): at a hint level with cables, a cable that arrives unplugged is an error; at a level without them a fitted part counts as
/// connected and nothing is found. It is about the whole machine and no one part, so it is not an <see cref="IMachineRule"/>, which is asked of each part.
/// </summary>
public static class UnpluggedCables
{
    /// <summary>The kind of the finding.</summary>
    public const string Kind = "cable";

    /// <summary>The errors of the machine of <paramref name="data"/> wired as <paramref name="cabling"/> says: one for each cable the job has unplugged.</summary>
    /// <exception cref="InvalidOperationException">The job names a cable the machine does not have, or its parts cannot be wired.</exception>
    public static IReadOnlyList<MachineProblem> Problems(ShopData data, Cabling cabling)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(cabling);
        if (!cabling.CablesPresent)
        {
            return [];
        }

        // the machine is opened as the game opens it, which wires it; the cover's travel and screws and the hold time play no part in that
        var cables = Shop.Open(data, coverTravel: 1, coverScrews: 1, holdSeconds: 1, cabling).Machine.Chassis.Cables;
        return [.. cables.Where(cable => data.Machine.LooseCables.Contains(cable.Id)).Select(cable => new MachineProblem(cable.Id, Kind, $"({cable.Name}) is unplugged", Severity.Error))];
    }
}
