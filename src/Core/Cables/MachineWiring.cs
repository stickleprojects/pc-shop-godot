using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using PcShop.Domain.Cables;
using PcShop.Domain.Chassis;

namespace PcShop.Core.Cables;

/// <summary>
/// The cables a machine has for the connectors of its parts (change 0038, R1): for each type of cable, in the order of the data, one cable for each source connector of its kind that
/// has connectors to serve, each serving as many as its type has plugs after the source end. A drive power lead of three plugs serves two drives, the first through the plug partway along
/// it; a lead with one drive to serve has two plugs. Every connector the machine has is marked as needing a plug, and every plug but those of the cables the job names as loose is put in.
/// </summary>
public static class MachineWiring
{
    /// <summary>
    /// The cables of a machine whose parts are <paramref name="owners"/> (in the order the cables are shared out: the supply, the board, its cards, the drives), made as <paramref name="types"/> say,
    /// all plugged in but those whose id is in <paramref name="loose"/>, which arrive with every plug out. A machine with no <paramref name="types"/> has no cables and needs none.
    /// </summary>
    /// <exception cref="InvalidOperationException">A connector's kind has no cable type, no source connector for it, or <paramref name="loose"/> names a cable the machine does not have; each is a fault of the data, and the message names it.</exception>
    public static IReadOnlyList<Cable> Build(IReadOnlyList<IConnectorOwner> owners, IReadOnlyList<CableType> types, IReadOnlyCollection<string> loose)
    {
        ArgumentNullException.ThrowIfNull(owners);
        ArgumentNullException.ThrowIfNull(types);
        ArgumentNullException.ThrowIfNull(loose);
        if (types.Count == 0)
        {
            return [];
        }

        var connectors = owners.SelectMany(owner => owner.Connectors).ToList();
        if (connectors.FirstOrDefault(connector => types.All(type => type.PlugKind != connector.Kind && !type.FarKinds.Contains(connector.Kind))) is { } unserved)
        {
            throw new InvalidOperationException($"no cable type has plugs of the kind '{unserved.Kind}' that the connector '{unserved.Id}' takes");
        }

        var cables = new List<Cable>();
        var fedFrom = new HashSet<Connector>();
        foreach (var type in types)
        {
            var sources = connectors.Where(connector => connector.Kind == type.PlugKind && connector.IsSource && !fedFrom.Contains(connector)).ToList();
            var sinks = type.FarKinds.Distinct().ToDictionary(kind => kind, kind => connectors.Where(connector => connector.Kind == kind && !connector.IsSource).ToList());
            var perCable = type.FarKinds.GroupBy(kind => kind).ToDictionary(group => group.Key, group => group.Count());
            var count = sinks.Max(entry => (entry.Value.Count + perCable[entry.Key] - 1) / perCable[entry.Key]);
            if (count > sources.Count)
            {
                throw new InvalidOperationException($"the connectors of the kinds {string.Join(", ", sinks.Keys.Select(kind => $"'{kind}'"))} need {count.ToString(CultureInfo.InvariantCulture)} cables of the type '{type.Id}', and the machine has {sources.Count.ToString(CultureInfo.InvariantCulture)} connectors of the kind '{type.PlugKind}' to feed them");
            }

            var next = sinks.Keys.ToDictionary(kind => kind, _ => 0);
            for (var index = 0; index < count; index++)
            {
                var served = new List<Connector>();
                foreach (var kind in type.FarKinds.Where(kind => next[kind] < sinks[kind].Count))
                {
                    served.Add(sinks[kind][next[kind]++]);
                }

                var id = index == 0 ? type.Id : $"{type.Id}.{(index + 1).ToString(CultureInfo.InvariantCulture)}";
                var cable = new Cable(id, type.Name, [type.PlugKind, .. served.Select(connector => connector.Kind)], type.FixedSource);
                cables.Add(cable);
                fedFrom.Add(sources[index]);
                List<Connector> ends = [sources[index], .. served];
                if (loose.Contains(id))
                {
                    // the plugs are out, and hang by the connectors they belong in; a fixed plug is never out
                    foreach (var (plug, connector) in cable.Plugs.Zip(ends))
                    {
                        if (plug.IsFixed)
                        {
                            Plug(cable, [connector], plug);
                        }
                        else
                        {
                            plug.WireTo(connector);
                        }
                    }
                }
                else
                {
                    Plug(cable, ends);
                }
            }
        }

        if (loose.FirstOrDefault(id => cables.All(cable => cable.Id != id)) is { } missing)
        {
            throw new InvalidOperationException($"'machine.unplugged' names '{missing}', which is not a cable of the machine: it has {string.Join(", ", cables.Select(cable => cable.Id))}");
        }

        // every connector that takes what a cable carries needs its plug, and every source a cable starts from; a spare outlet of the supply needs none
        foreach (var connector in connectors.Where(connector => !connector.IsSource || fedFrom.Contains(connector)))
        {
            connector.Need();
        }

        return cables;
    }

    private static void Plug(Cable cable, IReadOnlyList<Connector> connectors, Plug? only = null)
    {
        foreach (var (plug, connector) in (only is null ? cable.Plugs : [only]).Zip(connectors))
        {
            // each plug is of the kind of its connector, and the connectors are free when the machine is built
            if (plug.TryPlugIn(connector) is { } refusal)
            {
                throw new InvalidOperationException($"the cable '{cable.Id}' does not go in '{connector.Id}': {refusal.Reason()}");
            }
        }
    }
}
