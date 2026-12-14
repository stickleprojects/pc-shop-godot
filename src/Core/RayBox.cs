namespace PcShop.Core;

/// <summary>A quick test of whether a ray meets an axis-aligned box, used to skip the triangles of a mesh the ray cannot touch.</summary>
public static class RayBox
{
    /// <summary>
    /// True when the ray from (<paramref name="ox"/>, <paramref name="oy"/>, <paramref name="oz"/>) along
    /// (<paramref name="dx"/>, <paramref name="dy"/>, <paramref name="dz"/>) meets the box that spans
    /// <paramref name="min"/> to <paramref name="max"/> (each an x, y, z triple), at or after its origin.
    /// </summary>
    public static bool Hits(
        double ox, double oy, double oz, double dx, double dy, double dz, (double X, double Y, double Z) min, (double X, double Y, double Z) max)
    {
        var near = double.NegativeInfinity;
        var far = double.PositiveInfinity;
        return Slab(ox, dx, min.X, max.X, ref near, ref far)
            && Slab(oy, dy, min.Y, max.Y, ref near, ref far)
            && Slab(oz, dz, min.Z, max.Z, ref near, ref far);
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
