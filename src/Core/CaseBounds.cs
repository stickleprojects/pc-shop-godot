using System;
using System.Collections.Generic;
using Godot;

namespace PcShop.Core;

/// <summary>Where the case is, from the boxes of its meshes.</summary>
public static class CaseBounds
{
    // The middle of the case's height is the mean of its lowest and highest points: their sum is divided by this.
    private const float MeanDivisor = 2f;

    /// <summary>The smallest box that holds all of <paramref name="boxes"/>, or null when there are none.</summary>
    public static Aabb? Union(IEnumerable<Aabb> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        Aabb? union = null;
        foreach (var box in boxes)
        {
            union = union is { } so ? so.Merge(box) : box;
        }

        return union;
    }

    /// <summary>
    /// The point the camera looks at: on the turntable's vertical <paramref name="axis"/> (its X and Z), half way up
    /// the case, between the lowest bottom and the highest top of <paramref name="boxes"/> (the meshes' boxes in world
    /// space). With no boxes there is no height to take, so it is the axis point itself.
    /// </summary>
    public static Vector3 Centre(Vector3 axis, IEnumerable<Aabb> boxes)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        var any = false;
        var low = float.MaxValue;
        var high = float.MinValue;
        foreach (var box in boxes)
        {
            any = true;
            low = Mathf.Min(low, box.Position.Y);
            high = Mathf.Max(high, box.End.Y);
        }

        return any ? new Vector3(axis.X, (low + high) / MeanDivisor, axis.Z) : axis;
    }
}
