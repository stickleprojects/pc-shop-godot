using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace PcShop.Core.Cables;

/// <summary>What a set of laid cables looks like to the check (change 0038).</summary>
/// <param name="CableOverlaps">Sample pairs of two different cables closer than their radii together (cables that leave by the same hole, or meet at a plug, may touch near it).</param>
/// <param name="MinCableGap">The smallest gap between two different cables, centre distance minus the radii (negative where they overlap); infinity with fewer than two cables.</param>
/// <param name="PartHits">Samples of a cable inside a part's box (the ends, where a plug enters its own part, are not counted).</param>
/// <param name="OutOfBounds">Samples outside the case.</param>
/// <param name="Lengths">Each cable's length in metres.</param>
/// <param name="Worst">Where the closest pair of cables lies, for the message; empty when there is no pair.</param>
public sealed record CableReport(int CableOverlaps, float MinCableGap, int PartHits, int OutOfBounds, IReadOnlyList<float> Lengths, string Worst = "")
{
    private const float MillimetresPerMetre = 1000f;
    private const float CentimetresPerMetre = 100f;

    /// <summary>True when no cables overlap, none passes through a part and none leaves the case.</summary>
    public bool IsClean => CableOverlaps == 0 && PartHits == 0 && OutOfBounds == 0;

    /// <inheritdoc />
    public override string ToString()
    {
        var lengths = string.Join(", ", Lengths.Select(length => (length * CentimetresPerMetre).ToString("0", CultureInfo.InvariantCulture) + " cm"));
        var worst = Worst.Length > 0 ? ", worst " + Worst : "";
        return string.Create(CultureInfo.InvariantCulture, $"overlaps {CableOverlaps}, min gap {MinCableGap * MillimetresPerMetre:0.0} mm, part hits {PartHits}, out of bounds {OutOfBounds}, lengths [{lengths}]{worst}");
    }
}
