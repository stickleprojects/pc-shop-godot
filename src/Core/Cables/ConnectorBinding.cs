using System;
using System.Collections.Generic;
using System.Linq;
using PcShop.Domain.Cables;

namespace PcShop.Core.Cables;

/// <summary>
/// Which part of the machine a part of the scene is (change 0038): the scene has a model for each fitted part, and the chassis has an owner of connectors for each part that has some. A model is
/// matched to the first owner not yet taken whose connectors are the ones its data lists (the same ids and kinds, in order), so two disks of one model take their owners in the order they stand.
/// </summary>
public static class ConnectorBinding
{
    /// <summary>
    /// For each part (the connectors its data lists, in the order the parts stand in the scene), the index in <paramref name="owners"/> of the owner it is; -1 for a part with no connectors.
    /// </summary>
    /// <exception cref="InvalidOperationException">A part has connectors and no owner is left that has them: the scene and the machine disagree, and the message says so.</exception>
    public static IReadOnlyList<int> Claim(IReadOnlyList<IConnectorOwner> owners, IReadOnlyList<IReadOnlyList<ConnectorSpec>> parts)
    {
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentNullException.ThrowIfNull(parts);
        var taken = new HashSet<int>();
        var claimed = new List<int>();
        foreach (var specs in parts)
        {
            if (specs.Count == 0)
            {
                claimed.Add(-1);
                continue;
            }

            var found = Enumerable.Range(0, owners.Count).FirstOrDefault(index => !taken.Contains(index) && Matches(owners[index], specs), -1);
            if (found < 0)
            {
                throw new InvalidOperationException($"no owner of connectors in the machine has the connectors {string.Join(", ", specs.Select(spec => spec.Id))} that a part of the scene has");
            }

            taken.Add(found);
            claimed.Add(found);
        }

        return claimed;
    }

    private static bool Matches(IConnectorOwner owner, IReadOnlyList<ConnectorSpec> specs) =>
        owner.Connectors.Count == specs.Count && owner.Connectors.Zip(specs).All(pair => pair.First.Id == pair.Second.Id && pair.First.Kind == pair.Second.Kind);
}
