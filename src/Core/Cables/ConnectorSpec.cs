using System.Collections.Generic;
using PcShop.Domain.Cables;

namespace PcShop.Core.Cables;

/// <summary>One connector as a part's <c>part.json</c> gives it (docs/model-data.md): it never changes; each machine makes its own <see cref="Connector"/> from it.</summary>
/// <param name="Id">The connector's name on the part (<c>p8</c>); used once on a part.</param>
/// <param name="Kind">What plugs fit it (<see cref="ConnectorKinds"/>).</param>
/// <param name="Label">What the pointer reads on the connector: the part and what plugs in there (<c>Floppy drive: power</c>).</param>
/// <param name="SpareLabel">What it reads instead while the machine has no cable for it (<c>Spare drive power</c>); null to read <paramref name="Label"/> then too.</param>
/// <param name="Point">The point named in the part's model where a plug goes (<c>connector.p8</c>).</param>
/// <param name="IsSource">True when the connector feeds the cable plugged in it: the supply's outlets and the controller card's headers.</param>
/// <param name="Rails">The power rails the connector carries into its part; none for a ribbon.</param>
public sealed record ConnectorSpec(string Id, string Kind, string Point, bool IsSource, IReadOnlyList<string> Rails, string Label, string? SpareLabel = null)
{
    /// <summary>The prefix of a connector point's name in a model.</summary>
    public const string PointPrefix = "connector.";

    /// <summary>What the pointer reads on the connector: <see cref="SpareLabel"/>, when it has one, for a connector no cable belongs to.</summary>
    public string LabelFor(bool isNeeded) => isNeeded ? Label : SpareLabel ?? Label;

    /// <summary>A new, empty connector with this spec's facts.</summary>
    public Connector Make() => new(Id, Kind, IsSource, Rails);

    /// <summary>A new, empty connector for each of <paramref name="specs"/>, in order; none for null.</summary>
    public static IReadOnlyList<Connector> MakeAll(IReadOnlyList<ConnectorSpec>? specs)
    {
        if (specs is null || specs.Count == 0)
        {
            return [];
        }

        // a loop and no LINQ: every shop makes the connectors of its parts, and the engine's speed test opens hundreds of thousands
        var made = new Connector[specs.Count];
        for (var index = 0; index < made.Length; index++)
        {
            made[index] = specs[index].Make();
        }

        return made;
    }
}
