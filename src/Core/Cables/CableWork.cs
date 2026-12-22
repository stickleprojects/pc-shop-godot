using System.Collections.Generic;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>One run of a cable between two plugs (change 0038): where it starts and ends, and the way each plug points out of its part.</summary>
/// <param name="From">Where the run starts.</param>
/// <param name="FromNormal">The direction the plug at the start points out of its part.</param>
/// <param name="To">Where the run ends.</param>
/// <param name="ToNormal">The direction the plug at the end points out of its part.</param>
public sealed record CableLeg(Vector3 From, Vector3 FromNormal, Vector3 To, Vector3 ToNormal);

/// <summary>One cable to lay: its runs, one between each two plugs along it (two or three plugs make one or two runs), and the radius of the clearance it needs.</summary>
/// <param name="CableId">The cable's id.</param>
/// <param name="Legs">The runs, in order along the cable; each starts where the one before ended.</param>
/// <param name="Radius">Half the width of the clearance the cable needs, in metres.</param>
/// <param name="ExitLength">How far the cable runs straight out of each of its plugs, in metres (<see cref="CableType.ExitLength"/>).</param>
public sealed record CableJob(string CableId, IReadOnlyList<CableLeg> Legs, float Radius, float ExitLength = GridRouter.PlugExitLength);

/// <summary>
/// What a worker is given to lay (change 0038, R8): the cables to lay, in the order they are asked for, and the world they go through. Plain immutable data, so it can be handed to
/// a thread; what is laid already (<paramref name="Laid"/>) never moves.
/// </summary>
/// <param name="Jobs">The cables to lay.</param>
/// <param name="Parts">The boxes of the parts the cables must not pass through.</param>
/// <param name="Laid">The cables already laid, which the new ones go round and never move.</param>
/// <param name="Bounds">The inside of the case.</param>
public sealed record CableWork(IReadOnlyList<CableJob> Jobs, IReadOnlyList<Aabb> Parts, IReadOnlyList<LaidCable> Laid, Aabb Bounds);

/// <summary>What laying one cable gave: its route, or no route and the reason.</summary>
/// <param name="CableId">The cable's id.</param>
/// <param name="Path">The centre line from the cable's first plug to its last, or null when there is no route.</param>
/// <param name="Reason">Why there is no route; empty when there is one.</param>
/// <param name="Radius">The radius of the clearance the cable needed.</param>
public sealed record LaidJob(string CableId, IReadOnlyList<Vector3>? Path, string Reason, float Radius)
{
    /// <summary>True when the cable has a route.</summary>
    public bool Found => Path is not null;
}
