using System;
using Godot;

namespace PcShop.Presentation;

/// <summary>
/// Where each part lies in the parts box (R7): flat on the floor, each a little higher than the one below and shifted to alternate sides
/// so every part shows. The step between parts shrinks with the count, so the pile never rises out of the box, whatever the count.
/// </summary>
public static class PartsBoxLayout
{
    /// <summary>The most a part rises above the one below it, in metres: how far apart two parts show when the box is nearly empty.</summary>
    public const double MaxStepMetres = 0.006;

    /// <summary>
    /// The share of the free width beside a part that a part shifts to either side of the middle. Half would put it against a wall, so it is
    /// less, and a part shows clear of the walls.
    /// </summary>
    public const double WallClearShare = 0.25;

    /// <summary>
    /// How far part <paramref name="index"/> of <paramref name="count"/> is moved from where its own box <paramref name="part"/> stands, so that
    /// it lies inside <paramref name="inside"/> (the floor up to the wall tops, in the box's frame). The first part lies on the floor in the
    /// middle; later ones go up by the step and alternate to the right and the left.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">There is no such part, or the count is below one.</exception>
    public static Vector3 Place(int index, int count, Aabb inside, Aabb part)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
        var step = Step(count, inside.Size.Y - part.Size.Y);
        var sideRoom = Math.Max(0, inside.Size.X - part.Size.X) * WallClearShare;
        var side = index == 0 ? 0 : ((index & 1) == 1 ? sideRoom : -sideRoom);
        var centre = inside.GetCenter() - part.GetCenter();
        return new Vector3(
            (float)(centre.X + side),
            (float)(inside.Position.Y - part.Position.Y + (index * step)),
            centre.Z);
    }

    /// <summary>The inside of the box: the floor's own box, from its top up to <paramref name="wallTop"/> (all in the box's frame).</summary>
    public static Aabb Inside(Aabb floor, double wallTop) =>
        new(new Vector3(floor.Position.X, floor.End.Y, floor.Position.Z), new Vector3(floor.Size.X, (float)(wallTop - floor.End.Y), floor.Size.Z));

    // How far each part rises above the one below: the most, unless the pile would then rise past the room above the first part.
    private static double Step(int count, double roomAbove) =>
        count == 1 ? 0 : Math.Min(MaxStepMetres, Math.Max(0, roomAbove) / (count - 1));
}
