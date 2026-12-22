using System.Collections.Generic;
using System.Linq;

namespace PcShop.Domain.Cables;

/// <summary>A part with connectors (change 0038): it owns them, so it answers whether it is plugged in.</summary>
public interface IConnectorOwner
{
    /// <summary>The part's connectors, in the order of its data.</summary>
    IReadOnlyList<Connector> Connectors { get; }

    /// <summary>True when every connector of the part does what it is for (<see cref="Connector.IsLive"/>): with its cables plugged in at every end it needs, or with no cables in the machine.</summary>
    bool IsPluggedIn
    {
        get
        {
            // a loop and no LINQ: asked at every boot (the engine's speed test)
            for (var index = 0; index < Connectors.Count; index++)
            {
                if (!Connectors[index].IsLive)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
