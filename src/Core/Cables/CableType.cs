using System.Collections.Generic;

namespace PcShop.Core.Cables;

/// <summary>
/// A type of cable as <c>data/cables.json</c> gives it: its name, the kind of its plugs and how wide and thick it is. The first plug is the source end; a type with three
/// plugs has one partway along that serves a second drive.
/// </summary>
/// <param name="Id">The type's id (<c>drive-power</c>).</param>
/// <param name="Name">What the player sees under the pointer (<c>Drive power lead</c>).</param>
/// <param name="PlugKind">The kind of connector every plug of the type fits (<see cref="ConnectorKinds"/>).</param>
/// <param name="Plugs">How many plugs the longest cable of the type has, 2 or 3: the source end, then the plugs for the drives.</param>
/// <param name="Width">How wide the cable is, in metres: across a round lead, across a ribbon.</param>
/// <param name="Thickness">How thick the cable is, in metres: as <paramref name="Width"/> for a round lead, 1 mm or less for a ribbon.</param>
public sealed record CableType(string Id, string Name, string PlugKind, int Plugs, double Width, double Thickness)
{
    /// <summary>How many connectors that take the cable (not its source) one cable of the type serves.</summary>
    public int Serves => Plugs - 1;
}
