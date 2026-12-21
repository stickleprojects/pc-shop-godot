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
/// <param name="FixedSource">True when the plug at the source end is fixed to the part the cable comes from, as a power lead is to the supply: it never comes out (Kieron, 21 Dec 2026).</param>
public sealed record CableType(string Id, string Name, string PlugKind, int Plugs, double Width, double Thickness, bool FixedSource = false, string? Colour = null, IReadOnlyList<string>? FarPlugKinds = null)
{
    /// <summary>How many connectors that take the cable (not its source) one cable of the type serves.</summary>
    public int Serves => Plugs - 1;

    /// <summary>The kind of each plug after the source end, in order along the cable.</summary>
    public IReadOnlyList<string> FarKinds => FarPlugKinds ?? [.. Enumerable.Repeat(PlugKind, Serves)];

    /// <summary>The share of a ribbon's width its clearance reaches each side of its centre line: a ribbon lies flat, so it needs far less than half its width.</summary>
    public const double RibbonClearanceShare = 0.25;

    // A cable is a round lead when it is thicker than this share of its width.
    private const double RoundLeadShare = 0.5;

    // A round lead's radius is half its width.
    private const double HalfWidth = 0.5;

    /// <summary>True for a flat ribbon, which is much wider than it is thick.</summary>
    public bool IsRibbon => Thickness < Width * RoundLeadShare;

    /// <summary>Half the width of the room the cable needs along its run, in metres: a round lead's radius, a share of a ribbon's width.</summary>
    public float ClearanceRadius => (float)(Width * (IsRibbon ? RibbonClearanceShare : HalfWidth));
}
