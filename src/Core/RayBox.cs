using Godot;

namespace PcShop.Core;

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
