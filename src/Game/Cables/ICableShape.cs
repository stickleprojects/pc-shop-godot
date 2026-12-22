using System.Collections.Generic;
using Godot;

namespace PcShop.Game.Cables;

/// <summary>What a cable is drawn as (change 0038): the centre line a router found, how wide and thick the cable is, and what it is made of.</summary>
/// <param name="Path">The centre line, in the frame the shape's node is in.</param>
/// <param name="Width">How wide the cable is, in metres: across a round lead, across a ribbon.</param>
/// <param name="Thickness">How thick the cable is, in metres.</param>
/// <param name="Material">What the visible cable is made of.</param>
/// <param name="StartAcross">The way across the plug block at the start of the path: a ribbon leaves it lying that way.</param>
/// <param name="EndAcross">The way across the plug block at the end of the path.</param>
public sealed record CableDrawing(IReadOnlyList<Vector3> Path, float Width, float Thickness, Material Material, Vector3 StartAcross = default, Vector3 EndAcross = default);

/// <summary>Draws a cable's run from its centre line (change 0038, R7): the straight pair draws boxes (<see cref="BoxRunShape"/>), the curved pair a tube. Each piece it makes is a plain mesh, with no body, area or joint.</summary>
public interface ICableShape
{
    /// <summary>Adds the meshes of the run described by <paramref name="drawing"/> to <paramref name="parent"/>.</summary>
    void Build(Node3D parent, CableDrawing drawing);
}
