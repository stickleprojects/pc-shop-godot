using System;
using System.Collections.Generic;
using Godot;

namespace PcShop.Core.Checks;

/// <summary>
/// The measurements a slot type's data can name, each along one axis of the slot's own frame (the frame of the slot point, which a fitted part's model
/// shares): <c>width</c> across the slot (x), <c>reach</c> the way the slot points, out of the part it is in (y: how deep a drive goes into a bay, how
/// high a card stands) and <c>length</c> along the third axis (z: a drive's height, a card's length).
/// </summary>
public static class Measurements
{
    /// <summary>Across the slot: the slot frame's x axis.</summary>
    public const string Width = "width";

    /// <summary>The way the slot points: the slot frame's y axis.</summary>
    public const string Reach = "reach";

    /// <summary>Along the slot's third axis: the slot frame's z axis.</summary>
    public const string Length = "length";

    // The places of the three axes in a Vector3 and of the columns of a Basis.
    private const int AxisX = 0;
    private const int AxisY = 1;
    private const int AxisZ = 2;

    private static readonly Dictionary<string, int> Axes = new()
    {
        [Width] = AxisX,
        [Reach] = AxisY,
        [Length] = AxisZ,
    };

    private static readonly Dictionary<string, string> Labels = new()
    {
        [Width] = "width",
        [Reach] = "depth",
        [Length] = "height",
    };

    /// <summary>The names of the measurements, in the order the text lists them.</summary>
    public static IReadOnlyList<string> Names { get; } = [Width, Reach, Length];

    /// <summary>True when <paramref name="name"/> names a measurement.</summary>
    public static bool Exists(string name) => Axes.ContainsKey(name);

    /// <summary>The measurement <paramref name="name"/> of a part whose model is <paramref name="size"/> big along the slot frame's axes.</summary>
    public static double Of(Vector3 size, string name) => size[AxisIndex(name)];

    /// <summary>
    /// Where the measurement <paramref name="name"/> lies in a part whose slot is placed by <paramref name="placement"/> (the slot point's turn in that part's model):
    /// the part's axis it is nearest to, and the share of the measurement along it, 1 for a placement turned by quarter turns.
    /// </summary>
    public static (int Axis, double Share) AlongPart(Basis placement, string name)
    {
        var direction = AxisIndex(name) switch
        {
            AxisX => placement.Column0,
            AxisY => placement.Column1,
            _ => placement.Column2,
        };
        var axis = Math.Abs(direction.X) >= Math.Max(Math.Abs(direction.Y), Math.Abs(direction.Z)) ? AxisX : Math.Abs(direction.Y) >= Math.Abs(direction.Z) ? AxisY : AxisZ;
        return (axis, Math.Abs(direction[axis]));
    }

    /// <summary>
    /// The name a problem uses for the measurement <paramref name="name"/>: the one a person who changes the part's size would use (<c>width</c>, <c>depth</c>,
    /// <c>height</c>, as a drive in its bay stands), and not the name of a slot axis. Code and data keep the axis names.
    /// </summary>
    public static string Label(string name) => Labels.TryGetValue(name, out var label) ? label : throw new ArgumentOutOfRangeException(nameof(name), name, "not a measurement");

    private static int AxisIndex(string name) => Axes.TryGetValue(name, out var axis) ? axis : throw new ArgumentOutOfRangeException(nameof(name), name, "not a measurement");
}
