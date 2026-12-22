using System.Collections.Generic;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>
/// What one new cable needs routed (change 0038): where it starts and ends, each with the direction its plug points out of its part, its radius, and the world it goes through.
/// Plain immutable data, so a request can be handed to a worker thread and routed there as on the main thread.
/// </summary>
/// <param name="From">Where the cable starts (its plug's point).</param>
/// <param name="FromNormal">The direction the plug points out of its part.</param>
/// <param name="To">Where the cable ends.</param>
/// <param name="ToNormal">The direction the plug at the end points out of its part.</param>
/// <param name="Radius">Half the width of the clearance the cable needs, in metres.</param>
/// <param name="Parts">The boxes of the parts the cable must not pass through.</param>
/// <param name="Laid">The cables already laid, which the new one goes round and never moves.</param>
/// <param name="Bounds">The inside of the case: the cable stays in it.</param>
/// <param name="ExitLength">How far the cable runs straight out of each plug before it may turn, in metres.</param>
public sealed record CableRequest(Vector3 From, Vector3 FromNormal, Vector3 To, Vector3 ToNormal, float Radius, IReadOnlyList<Aabb> Parts, IReadOnlyList<LaidCable> Laid, Aabb Bounds, float ExitLength = GridRouter.PlugExitLength);
