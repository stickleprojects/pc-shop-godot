using System.Collections.Generic;
using Godot;

namespace PcShop.Core.Cables;

/// <summary>A cable already laid (change 0038): its centre line as samples, and its radius (for a ribbon, the radius of the clearance it needs). A laid cable never moves.</summary>
/// <param name="Path">The centre line, from one end to the other.</param>
/// <param name="Radius">Half the width of the clearance the cable needs, in metres.</param>
public sealed record LaidCable(IReadOnlyList<Vector3> Path, float Radius);
