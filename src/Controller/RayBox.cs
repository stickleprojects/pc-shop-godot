using Godot;

namespace PcShop.Controller;

/// <summary>A quick test of whether a ray meets an axis-aligned box, used to skip the triangles of a mesh the ray cannot touch.</summary>
public static class RayBox
{
    /// <summary>
    /// True when the ray from <paramref name="origin"/> along <paramref name="direction"/> meets
    /// <paramref name="box"/>, at or after its origin.
    /// </summary>
    public static bool Hits(Vector3 origin, Vector3 direction, Aabb box)
    {
        var near = double.NegativeInfinity;
        var far = double.PositiveInfinity;
        return Slab(origin.X, direction.X, box.Position.X, box.End.X, ref near, ref far)
            && Slab(origin.Y, direction.Y, box.Position.Y, box.End.Y, ref near, ref far)
            && Slab(origin.Z, direction.Z, box.Position.Z, box.End.Z, ref near, ref far);
    }

    /// <summary>
    /// How far along the ray from <paramref name="from"/> in <paramref name="direction"/> the point
    /// <paramref name="hit"/> (on the ray) lies, in the units the ray's own length is not: the distance in
    /// direction lengths, divided by <paramref name="scale"/> (the factor the ray and the mesh were enlarged by to
    /// be tested). Null when the direction has no length or the scale is not positive: there is no ray to measure on.
    /// </summary>
    public static double? Distance(Vector3 from, Vector3 direction, Vector3 hit, double scale)
    {
        var lengthSquared = direction.LengthSquared();
        if (lengthSquared == 0 || scale <= 0)
        {
            return null;
        }

        return (hit - from).Dot(direction) / lengthSquared / scale;
    }

    /// <summary>The nearer of <paramref name="nearest"/> (null for none yet) and <paramref name="distance"/>.</summary>
    public static double Nearer(double? nearest, double distance) =>
        nearest is { } known && known <= distance ? known : distance;

    // Narrows the span [near, far] of the ray that lies inside the slab on one axis; false when none is left.
    private static bool Slab(double origin, double direction, double low, double high, ref double near, ref double far)
    {
        if (direction == 0)
        {
            return origin >= low && origin <= high;
        }

        var a = (low - origin) / direction;
        var b = (high - origin) / direction;
        near = System.Math.Max(near, System.Math.Min(a, b));
        far = System.Math.Min(far, System.Math.Max(a, b));
        return far >= 0 && near <= far;
    }
}
