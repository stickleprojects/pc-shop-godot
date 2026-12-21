using System;
using System.Collections.Generic;
using System.Linq;

namespace PcShop.Domain.Cables;

/// <summary>
/// A cable (change 0038): two or three plugs, the first the source end, and the name the player sees. It records no state of its own: whether a plug is in a connector is the
/// plug's and the connector's.
/// </summary>
public sealed class Cable
{
    /// <summary>A cable called <paramref name="id"/>, whose source end is fixed to its part when <paramref name="fixedSource"/> (a power lead at the supply); called, shown as <paramref name="name"/>, with a plug of each of <paramref name="plugKinds"/>, in order along it (two or three).</summary>
    public Cable(string id, string name, IReadOnlyList<string> plugKinds, bool fixedSource = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(plugKinds);
        if (plugKinds.Count is < MinPlugs or > MaxPlugs)
        {
            throw new ArgumentException($"a cable has {MinPlugs} or {MaxPlugs} plugs", nameof(plugKinds));
        }

        Id = id;
        Name = name;
        Plugs = [.. plugKinds.Select((kind, index) => new Plug(this, index, kind, fixedSource && index == 0))];
    }

    /// <summary>The fewest plugs a cable has: one at each end.</summary>
    public const int MinPlugs = 2;

    /// <summary>The most plugs a cable has: the ends and one partway along.</summary>
    public const int MaxPlugs = 3;

    /// <summary>The cable's id (<c>drive-power</c>; a second of the same type is <c>drive-power.2</c>), which a job names to have it arrive loose.</summary>
    public string Id { get; }

    /// <summary>What the player sees under the pointer (<c>Drive power lead</c>).</summary>
    public string Name { get; }

    /// <summary>The plugs, in order along the cable.</summary>
    public IReadOnlyList<Plug> Plugs { get; }

    /// <summary>The plug at the source end.</summary>
    public Plug SourcePlug => Plugs[0];

    /// <summary>True while every plug is in a connector.</summary>
    public bool IsPluggedAtEveryEnd => Plugs.All(plug => plug.IsPluggedIn);
}
