using System.Collections.Generic;
using System.Linq;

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
/// <param name="Colour">The cable's colour as <c>#rrggbb</c>, or null for the game's default (the drawing's own).</param>
/// <param name="FarPlugKinds">The kinds of the plugs after the source end, one for each, when they differ from <paramref name="PlugKind"/> (a drive power lead's Molex plug for a hard disk and Berg plug for a floppy); null when every plug is of <paramref name="PlugKind"/>.</param>
/// <param name="PlugWidth">How wide the block of a plug is drawn, in metres, or null for the game's default (worked out from <paramref name="Width"/>): a ribbon's plug is far wider than the ribbon.</param>
public sealed record CableType(string Id, string Name, string PlugKind, int Plugs, double Width, double Thickness, string? Colour = null, IReadOnlyList<string>? FarPlugKinds = null, double? PlugWidth = null)
{
    /// <summary>How many connectors that take the cable (not its source) one cable of the type serves.</summary>
    public int Serves => Plugs - 1;

    /// <summary>The kind of each plug after the source end, in order along the cable.</summary>
    public IReadOnlyList<string> FarKinds => FarPlugKinds ?? [.. Enumerable.Repeat(PlugKind, Serves)];

    // A cable needs half its width each side of its centre line.
    private const double HalfWidth = 0.5;

    /// <summary>Half the width of the room the cable needs along its run, in metres: half its width.</summary>
    public float ClearanceRadius => (float)(Width * HalfWidth);

    /// <summary>True for a flat ribbon: thinner than it is wide.</summary>
    public bool IsRibbon => Thickness < Width;

    /// <summary>How far the cable runs straight out of its plugs, in metres: farther for a ribbon, which keeps a flat end and needs room to twist before it turns.</summary>
    public float ExitLength => IsRibbon ? GridRouter.RibbonExitLength : GridRouter.PlugExitLength;
}
