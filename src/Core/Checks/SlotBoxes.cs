using System;
using Godot;

namespace PcShop.Core.Checks;

/// <summary>
/// The two boxes a type of slot stands for, in the slot's own frame (x the width, y the reach, z the length; the origin is the slot point). The <i>mouth</i> is as big
/// as the slot type's opening in each measurement it fixes and flat in the others; the <i>room</i> is the same with the standard size in each measurement the type has
/// one, starting where the type says (<see cref="SlotTypeRules.RoomStart"/>). A flat side is made the touch allowance thick on each side, so flat boxes in one plane
/// overlap by more than the allowance.
/// </summary>
internal static class SlotBoxes
{
    private const float Half = 0.5f;
    private const float BothSides = 2;

    /// <summary>The box of the slot's opening, centred on the slot point.</summary>
    public static Aabb Mouth(SlotTypeRules type, double touch)
    {
        ArgumentNullException.ThrowIfNull(type);
        var size = Extents(type, withStandard: false);
        var half = new Vector3(Math.Max(size.X * Half, (float)touch), Math.Max(size.Y * Half, (float)touch), Math.Max(size.Z * Half, (float)touch));
        return new Aabb(-half, half + half);
    }

    /// <summary>The box a standard-size part needs in the slot.</summary>
    public static Aabb Room(SlotTypeRules type, double touch)
    {
        ArgumentNullException.ThrowIfNull(type);
        var size = Extents(type, withStandard: true);
        var start = new Vector3(Start(type, Measurements.Width, size.X), Start(type, Measurements.Reach, size.Y), Start(type, Measurements.Length, size.Z));
        var thick = new Vector3(Math.Max(size.X, BothSides * (float)touch), Math.Max(size.Y, BothSides * (float)touch), Math.Max(size.Z, BothSides * (float)touch));
        return new Aabb(start - ((thick - size) * Half), thick);
    }

    // The size of the box along each of the slot's axes: the opening's measurement, or with the standard the larger of the two; 0 where neither has one.
    private static Vector3 Extents(SlotTypeRules type, bool withStandard)
    {
        double Along(string measurement)
        {
            var opening = type.Opening.TryGetValue(measurement, out var fixedSize) ? fixedSize : 0;
            return withStandard && type.Standard.TryGetValue(measurement, out var standard) ? Math.Max(opening, standard) : opening;
        }

        return new Vector3((float)Along(Measurements.Width), (float)Along(Measurements.Reach), (float)Along(Measurements.Length));
    }

    private static float Start(SlotTypeRules type, string measurement, float size) => (float)type.RoomStart(measurement, size);
}
